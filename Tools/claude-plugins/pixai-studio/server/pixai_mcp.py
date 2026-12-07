#!/usr/bin/env python3
"""PixAI Studio MCP server (stdio, Python standard library only).

Two kinds of tools:
  * Work without an API key (free account): model / LoRA search, size configs,
    color palette presets, inpaint constraints, local mask / outpaint canvas
    builders, and a dry run of every generation request that also prints the
    matching pixai.art web settings.
  * Need an API key (PixAI membership): upload, image generation with
    reference images / LoRAs / palettes, inpaint / outpaint / redraw,
    image-to-video, reference video, task polling and downloads.

API key: environment variable PIXAI_API_KEY, or the first line of
~/.pixai/api_key . The key is never printed or logged.

API facts were taken from https://platform.pixai.art/openapi.json (2026-11-23).
"""

import base64
import datetime as _dt
import hashlib
import json
import os
import struct
import sys
import time
import traceback
import urllib.error
import urllib.parse
import urllib.request
import zlib

SERVER_NAME = "pixai-studio"
SERVER_VERSION = "0.1.0"
API = "https://api.pixai.art/v2"
UA = "pixai-studio-mcp/0.1"

MODELS = {
    "tsubaki3": "2024383379556065549",
    "tsubaki.3": "2024383379556065549",
    "tsubaki2": "1983308862240288769",
    "tsubaki.2": "1983308862240288769",
    "haruka2": "1861558740588989558",
    "haruka v2": "1861558740588989558",
    "hoshino2": "1954632828118619567",
    "hoshino v2": "1954632828118619567",
}
MODEL_NAMES = {
    "2024383379556065549": "Tsubaki.3 (DiT)",
    "1983308862240288769": "Tsubaki.2 (DiT)",
    "1861558740588989558": "Haruka v2 (SDXL)",
    "1954632828118619567": "Hoshino v2 (SDXL)",
}
TSUBAKI3 = MODELS["tsubaki3"]
DIT_MODELS = {MODELS["tsubaki3"], MODELS["tsubaki2"]}

ASPECTS = ["1:1", "2:3", "3:2", "3:4", "4:3", "3:5", "5:3", "9:16", "16:9", "1:3", "3:1"]
STYLE_PRESETS = [
    "anime-watercolor-impasto", "art-crayon", "bold-line-soft-color", "chibi", "classic-japanese",
    "clean-flat-illustration", "colored-pencil-grain", "cool-warm-oil-contrast", "desaturated-cool",
    "flat-anime-pastel", "glossy-glass-anime", "grey-blocks-lineless", "hard-line-monochrome-accent",
    "high-contrast-retro-vivid", "holographic", "korean-style", "lineart-watercolor-airy",
    "low-saturation-expressive-eyes", "lucid-dreamy", "luminous-retro-impasto", "minimal-flat-color",
    "modern-oil-glamour", "moe-pastel", "oil-watercolor-blend", "painterly-doodle", "paper-watercolor",
    "pencil-sketch", "poster-graffiti", "retro-comic-fusion", "retro-oil-glamour", "retro-tv-anime",
    "semi-realistic", "stable-vaporwave", "tinted-sketch", "vintage-collage",
]

ERROR_HINTS = {
    "UNAUTHORIZED": "API 키가 틀렸거나 만료됐어요. pixai.art 프로필 > API 설정에서 키를 다시 확인하세요.",
    "REQUIRE_MEMBERSHIP": "이 기능은 PixAI 멤버십이 필요해요 (예: 영상 생성, 일부 모드/해상도).",
    "INSUFFICIENT_BALANCE": "크레딧이 부족해요. 일일 크레딧을 받거나 충전하세요.",
    "WAITING_NUM_EXCEEDED": "대기 중 작업이 10개를 넘었어요. 앞 작업이 끝난 뒤 다시 보내세요.",
    "LORA_NUM_EXCEEDED": "요금제가 허용하는 LoRA 개수를 넘었어요 (무료 3개).",
    "IMAGE_SIZE_NOT_ALLOWED": "width/height가 모델의 허용 범위나 step 배수가 아니에요. pixai_size_config로 확인하세요.",
    "INPUT_IMAGE_TOO_LARGE": "입력 이미지가 너무 커요. 레퍼런스는 가로세로 모두 4000px 미만이어야 해요.",
    "FILE_NOT_FOUND": "미디어 ID가 없거나 만료됐어요. 로컬 파일 경로로 다시 넘기면 새로 업로드해요.",
    "MEDIA_NOT_FOUND": "미디어 ID가 없거나 만료됐어요. 로컬 파일 경로로 다시 넘기면 새로 업로드해요.",
    "NSFW_PROMPT_REJECTED": "프롬프트가 성인 콘텐츠 필터에 걸렸어요. 표현을 바꿔 보세요.",
    "NSFW_PROMPTS_DETECTED": "프롬프트가 성인 콘텐츠 필터에 걸렸어요. 표현을 바꿔 보세요.",
    "MODEL_VERSION_NOT_EXISTS": "modelVersionId(또는 영상 model)가 없어요. 모델 '버전' ID인지 확인하세요.",
    "SDEDIT_NOT_AVAILABLE": "이 인페인트 프리셋에는 redraw 프리셋이 없어요. pixai_inpaint_constraints로 확인하세요.",
    "INVALID_INPUT": "이 모델/요금제에서 쓸 수 없는 값이 있어요 (예: mode).",
    "INVALID_ARGUMENT": "이 모델에서 지원하지 않는 필드가 있어요 (예: SDXL에 mode, DiT에 sampling).",
    "BAD_REQUEST": "요청이 거부됐어요. contextImages·colorPalette는 Tsubaki.3 전용이에요.",
}

NO_KEY_MSG = (
    "PixAI API 키가 없어서 실제 생성은 하지 않았어요.\n"
    "- 개인 API 키는 PixAI 멤버십(Starter 이상) 가입 후 pixai.art 프로필 > API 설정에서 바로 만들 수 있어요.\n"
    "- 키를 만들면 환경 변수 PIXAI_API_KEY 또는 파일 ~/.pixai/api_key 에 넣고 Claude Code를 다시 시작하세요.\n"
    "- 그 전까지는 아래 '웹에서 그대로 하는 법'대로 pixai.art 생성 패널에 입력하면 같은 결과를 얻을 수 있어요."
)


# --------------------------------------------------------------------------- utils

def log(*a):
    print("[pixai-studio]", *a, file=sys.stderr, flush=True)


def api_key():
    k = os.environ.get("PIXAI_API_KEY", "").strip()
    if k:
        return k
    p = os.path.join(os.path.expanduser("~"), ".pixai", "api_key")
    try:
        with open(p, "r", encoding="utf-8") as f:
            return f.readline().strip()
    except OSError:
        return ""


class ApiError(Exception):
    def __init__(self, status, code, message, data=None):
        super().__init__(f"{status} {code}: {message}")
        self.status, self.code, self.message, self.data = status, code, message, data

    def explain(self):
        hint = ERROR_HINTS.get(self.code, "")
        s = f"PixAI 오류 {self.status} {self.code}: {self.message}"
        if self.data:
            s += "\n세부: " + json.dumps(self.data, ensure_ascii=False)[:1500]
        if hint:
            s += "\n힌트: " + hint
        return s


def http(method, url, body=None, auth=True, headers=None, raw=False, timeout=120):
    h = {"User-Agent": UA, "Accept": "application/json"}
    if headers:
        h.update(headers)
    data = None
    if body is not None:
        if isinstance(body, (bytes, bytearray)):
            data = bytes(body)
        else:
            data = json.dumps(body).encode("utf-8")
            h["Content-Type"] = "application/json"
    if auth:
        k = api_key()
        if k:
            h["Authorization"] = "Bearer " + k
    req = urllib.request.Request(url, data=data, method=method, headers=h)
    try:
        with urllib.request.urlopen(req, timeout=timeout) as r:
            payload = r.read()
            if raw:
                return payload, r.headers.get("Content-Type", "")
            if not payload:
                return None
            return json.loads(payload.decode("utf-8"))
    except urllib.error.HTTPError as e:
        txt = e.read().decode("utf-8", "replace")
        try:
            j = json.loads(txt)
            raise ApiError(e.code, j.get("code", "HTTP_%d" % e.code), j.get("message", txt[:500]), j.get("data"))
        except (ValueError, AttributeError):
            raise ApiError(e.code, "HTTP_%d" % e.code, txt[:500])


def api(method, path, body=None, query=None, auth=True):
    url = API + path
    if query:
        q = {k: v for k, v in query.items() if v is not None and v != ""}
        if q:
            url += "?" + urllib.parse.urlencode(q)
    return http(method, url, body=body, auth=auth)


def require_key():
    if not api_key():
        raise ToolError(NO_KEY_MSG)


class ToolError(Exception):
    pass


def resolve_model(m):
    if not m:
        return TSUBAKI3
    m = str(m).strip()
    return MODELS.get(m.lower(), m)


def resolve_path(p):
    p = os.path.expanduser(str(p))
    if not os.path.isabs(p):
        p = os.path.join(os.getcwd(), p)
    return os.path.normpath(p)


def looks_like_path(s):
    s = str(s)
    return (not s.isdigit()) and (os.sep in s or "/" in s or "." in os.path.basename(s))


def mime_of(path):
    ext = os.path.splitext(path)[1].lower()
    return {".png": "image/png", ".jpg": "image/jpeg", ".jpeg": "image/jpeg", ".webp": "image/webp",
            ".gif": "image/gif", ".mp3": "audio/mpeg", ".wav": "audio/wav", ".mp4": "video/mp4"}.get(ext, "application/octet-stream")


def ext_of(content_type, url):
    ct = (content_type or "").split(";")[0].strip().lower()
    m = {"image/png": ".png", "image/jpeg": ".jpg", "image/webp": ".webp", "image/gif": ".gif",
         "video/mp4": ".mp4", "audio/mpeg": ".mp3", "audio/wav": ".wav"}
    if ct in m:
        return m[ct]
    e = os.path.splitext(urllib.parse.urlparse(url).path)[1]
    return e if e and len(e) <= 5 else ".bin"


def now_iso():
    return _dt.datetime.now().astimezone().isoformat(timespec="seconds")


# --------------------------------------------------------------- upload cache

CACHE_PATH = os.path.join(os.path.expanduser("~"), ".pixai", "upload_cache.json")
CACHE_TTL = 6 * 3600


def _cache_load():
    try:
        with open(CACHE_PATH, "r", encoding="utf-8") as f:
            return json.load(f)
    except (OSError, ValueError):
        return {}


def _cache_save(c):
    try:
        os.makedirs(os.path.dirname(CACHE_PATH), exist_ok=True)
        with open(CACHE_PATH, "w", encoding="utf-8") as f:
            json.dump(c, f)
    except OSError:
        pass


def upload_file(path, ephemeral=True, use_cache=True):
    require_key()
    path = resolve_path(path)
    if not os.path.isfile(path):
        raise ToolError(f"파일이 없어요: {path}")
    with open(path, "rb") as f:
        data = f.read()
    digest = hashlib.sha1(data).hexdigest() + (":e" if ephemeral else ":p")
    cache = _cache_load()
    hit = cache.get(digest)
    if use_cache and hit and time.time() - hit["t"] < CACHE_TTL:
        return hit["id"], True
    kind = "audio" if mime_of(path).startswith("audio/") else "image"
    up = api("POST", f"/media/{kind}/upload-url", {"isEphemeral": bool(ephemeral)})
    # presigned URL: no Authorization header
    http("PUT", up["uploadUrl"], body=data, auth=False, headers={"Content-Type": mime_of(path)}, raw=True, timeout=300)
    reg_body = {"externalId": up["externalId"]}
    if kind == "image":
        reg_body["isEphemeral"] = bool(ephemeral)
    media = api("POST", f"/media/{kind}/register", reg_body)
    cache[digest] = {"id": media["id"], "t": time.time(), "path": path}
    _cache_save(cache)
    return media["id"], False


def to_media_id(x, ephemeral=True, notes=None):
    """Media ID as-is, or upload a local file and return its ID."""
    if x is None or x == "":
        return None
    x = str(x).strip()
    if x.isdigit():
        return x
    mid, cached = upload_file(x, ephemeral=ephemeral)
    if notes is not None:
        notes.append(f"업로드: {x} → media {mid}" + (" (캐시)" if cached else ""))
    return mid


# ------------------------------------------------------------ task handling

def poll_task(task_id, max_wait=300):
    deadline = time.time() + max_wait
    task = None
    while True:
        try:
            task = api("GET", f"/task/{task_id}")
        except ApiError as e:
            if e.status != 404:  # a brand-new task can answer 404 for a moment
                raise
        if task and task.get("status") in ("completed", "failed", "cancelled"):
            return task
        if time.time() > deadline:
            return task or {"id": task_id, "status": "unknown"}
        time.sleep(2.0)  # docs: no more than once every 1.5 s


def media_batch(ids):
    ids = [str(i) for i in ids if i]
    if not ids:
        return {}
    res = api("GET", "/media/batch", query={"ids": ",".join(ids)})
    return {m["id"]: m for m in (res or [])}


def media_url(m, variant="PUBLIC"):
    for u in m.get("urls") or []:
        if u.get("variant") == variant:
            return u.get("url")
    return None


def download(url, dest_no_ext):
    data, ct = http("GET", url, auth=False, raw=True, timeout=300)
    path = dest_no_ext + ext_of(ct, url)
    os.makedirs(os.path.dirname(path), exist_ok=True)
    with open(path, "wb") as f:
        f.write(data)
    return path


def collect_outputs(task, save_dir, prefix, preview=True, max_preview=4):
    """Download every output of a finished task. Returns (files, preview_blocks, media)."""
    outs = task.get("outputs") or {}
    files, blocks = [], []
    save_dir = resolve_path(save_dir)
    tid = task.get("id", "task")
    ids = list(outs.get("mediaIds") or [])
    vid = outs.get("videoMediaId")
    media = media_batch(ids + ([vid] if vid else []))
    if vid and vid in media and media[vid].get("fileUrl"):
        files.append(download(media[vid]["fileUrl"], os.path.join(save_dir, f"{prefix}_{tid}_video")))
    urls_fallback = outs.get("mediaUrls") or []
    for i, mid in enumerate(ids):
        m = media.get(mid, {})
        url = media_url(m, "PUBLIC") or (urls_fallback[i] if i < len(urls_fallback) else None)
        if not url:
            continue
        name = f"{prefix}_{tid}_{i + 1}" if not vid else f"{prefix}_{tid}_poster"
        files.append(download(url, os.path.join(save_dir, name)))
        if preview and len(blocks) < max_preview:
            turl = media_url(m, "THUMBNAIL") or media_url(m, "STILL_THUMBNAIL")
            if turl:
                try:
                    data, ct = http("GET", turl, auth=False, raw=True, timeout=60)
                    if len(data) < 1_500_000 and ct.startswith("image/"):
                        blocks.append({"type": "image", "data": base64.b64encode(data).decode("ascii"),
                                       "mimeType": ct.split(";")[0]})
                except Exception as e:  # preview is best effort
                    log("preview failed", e)
    return files, blocks, media


def write_log(save_dir, entry):
    save_dir = resolve_path(save_dir)
    os.makedirs(save_dir, exist_ok=True)
    with open(os.path.join(save_dir, "pixai_log.jsonl"), "a", encoding="utf-8") as f:
        f.write(json.dumps(entry, ensure_ascii=False) + "\n")


def finish(task, args, request_body, kind, notes):
    """Shared tail of every generation tool: wait, download, log, report."""
    wait = args.get("wait", True)
    save_dir = args.get("save_dir") or "pixai_out"
    prefix = args.get("file_prefix") or kind
    lines = list(notes)
    lines.append(f"작업 ID: {task['id']} (상태 {task.get('status')})")
    blocks = []
    if wait:
        task = poll_task(task["id"], int(args.get("max_wait_seconds", 300 if kind != "video" else 900)))
        lines.append(f"최종 상태: {task.get('status')}  · 차감 크레딧: {task.get('paidQuota', '?')}")
        if task.get("status") == "completed":
            files, blocks, media = collect_outputs(task, save_dir, prefix, preview=args.get("preview", True))
            outs = task.get("outputs") or {}
            lines.append("시드: " + str(outs.get("seed", "?")))
            lines.append("출력 media ID (다음 contextImages/편집에 그대로 사용 가능): " + ", ".join(outs.get("mediaIds") or []))
            lines.append("저장한 파일:\n" + "\n".join("  " + p for p in files))
            write_log(save_dir, {"time": now_iso(), "kind": kind, "taskId": task["id"],
                                 "model": MODEL_NAMES.get(str(request_body.get("modelVersionId")), request_body.get("modelVersionId") or request_body.get("model") or request_body.get("modelPreset")),
                                 "request": request_body, "seed": outs.get("seed"),
                                 "mediaIds": outs.get("mediaIds"), "files": files, "paidQuota": task.get("paidQuota")})
            lines.append(f"기록: {os.path.join(resolve_path(save_dir), 'pixai_log.jsonl')}")
        elif task.get("status") in ("failed", "cancelled"):
            msg = (task.get("taskStatusMsgI18n") or {}).get("defaultMessage", "")
            lines.append("실패 이유: " + (msg or "알 수 없음"))
        else:
            lines.append("아직 안 끝났어요. 나중에 pixai_get_task로 받아 오세요.")
    else:
        lines.append("wait=false: pixai_get_task로 결과를 받아 오세요.")
    return lines, blocks


# ------------------------------------------------------------ web recipe text

def web_recipe(body, ref_labels=None):
    mid = str(body.get("modelVersionId", ""))
    out = ["[웹에서 그대로 하는 법 — pixai.art > Generate]"]
    out.append(f"1. 모델: {MODEL_NAMES.get(mid, mid)}")
    if body.get("width"):
        out.append(f"2. 크기: {body['width']}×{body['height']} (웹에서는 가장 가까운 비율 선택)")
    else:
        out.append(f"2. 비율: {body.get('aspectRatio', '1:1')}  · 해상도: {body.get('size', '1k')}")
    if body.get("mode"):
        out.append(f"3. 모드: {body['mode']}")
    st = body.get("style")
    if st:
        out.append("4. 스타일: " + (f"프리셋 '{st.get('key')}'" if st.get("type") == "preset" else "커스텀 스타일 문장을 프롬프트 맨 앞에"))
    if ref_labels:
        out.append("5. Smart Reference(레퍼런스)에 순서대로 첨부: " + " / ".join(f"image{i + 1} = {r}" for i, r in enumerate(ref_labels)))
        out.append("   웹 프롬프트에서는 image1 → @image1 처럼 @를 붙여 지칭")
    if body.get("loras"):
        out.append("6. LoRA: " + ", ".join(f"{l['modelId']} (가중치 {l.get('weight', 1)})" for l in body["loras"]))
        out.append("   ⚠ Tsubaki.3 레퍼런스와 LoRA는 웹에서 같이 못 써요")
    if body.get("colorPalette"):
        cp = body["colorPalette"]
        cols = []
        for part in ("overall", "background", "character"):
            if (cp.get("palette") or {}).get(part):
                cols.append(part + ": " + ", ".join(f"{c['hex']} {c['ratio']}%" for c in cp["palette"][part]["colors"]))
        out.append("7. 컬러 팔레트: " + ("프리셋 " + cp.get("name", cp.get("id", "")) if cp.get("source") == "preset" else "직접 입력 — " + " | ".join(cols)))
    out.append(f"8. 생성 매수: {body.get('batchSize', 1)}장 (4장 = 2장 값)")
    out.append(f"9. Prompt Helper: {'켬' if body.get('promptHelper', 'enable') != 'disable' else '끔 (영어 프롬프트 그대로)'}")
    if body.get("seed") is not None:
        out.append(f"10. 시드: {body['seed']}")
    out.append("프롬프트 ↓\n" + body.get("prompt", ""))
    if body.get("negativePrompt"):
        out.append("네거티브 ↓\n" + body["negativePrompt"])
    return "\n".join(out)


# --------------------------------------------------------------- tiny PNG io

def image_size(path):
    with open(path, "rb") as f:
        head = f.read(32)
        if head[:8] == b"\x89PNG\r\n\x1a\n":
            return struct.unpack(">II", head[16:24])
        if head[:2] == b"\xff\xd8":
            f.seek(2)
            while True:
                b = f.read(1)
                while b and b != b"\xff":
                    b = f.read(1)
                while b == b"\xff":
                    b = f.read(1)
                if not b:
                    break
                marker = b[0]
                if marker in (0xC0, 0xC1, 0xC2, 0xC3, 0xC5, 0xC6, 0xC7, 0xC9, 0xCA, 0xCB, 0xCD, 0xCE, 0xCF):
                    f.read(3)
                    h, w = struct.unpack(">HH", f.read(4))
                    return w, h
                seg = struct.unpack(">H", f.read(2))[0]
                f.seek(seg - 2, 1)
        if head[:4] == b"RIFF" and head[8:12] == b"WEBP":
            f.seek(12)
            chunk = f.read(4)
            f.read(4)
            d = f.read(10)
            if chunk == b"VP8X":
                return 1 + int.from_bytes(d[4:7], "little"), 1 + int.from_bytes(d[7:10], "little")
            if chunk == b"VP8 ":
                return struct.unpack("<HH", d[6:10])[0] & 0x3FFF, struct.unpack("<HH", d[6:10])[1] & 0x3FFF
            if chunk == b"VP8L":
                bits = int.from_bytes(d[1:5], "little")
                return (bits & 0x3FFF) + 1, ((bits >> 14) & 0x3FFF) + 1
    raise ToolError(f"크기를 읽을 수 없는 이미지 형식이에요: {path}")


def png_read_rgb(path):
    """Decode an 8-bit, non-interlaced PNG to (w, h, bytearray RGB)."""
    with open(path, "rb") as f:
        data = f.read()
    if data[:8] != b"\x89PNG\r\n\x1a\n":
        raise ToolError("마스크 처리용 원본은 PNG여야 해요 (JPEG/WebP는 Photoshop에서 PNG로 저장해 주세요).")
    pos, idat, plte, trns = 8, [], None, None
    w = h = depth = ctype = interlace = 0
    while pos < len(data):
        ln = struct.unpack(">I", data[pos:pos + 4])[0]
        typ = data[pos + 4:pos + 8]
        chunk = data[pos + 8:pos + 8 + ln]
        pos += 12 + ln
        if typ == b"IHDR":
            w, h, depth, ctype, _, _, interlace = struct.unpack(">IIBBBBB", chunk)
        elif typ == b"PLTE":
            plte = chunk
        elif typ == b"tRNS":
            trns = chunk
        elif typ == b"IDAT":
            idat.append(chunk)
        elif typ == b"IEND":
            break
    if depth != 8 or interlace:
        raise ToolError("8비트 · 비인터레이스 PNG만 처리할 수 있어요. Photoshop에서 8비트 PNG로 다시 저장해 주세요.")
    bpp = {0: 1, 2: 3, 3: 1, 4: 2, 6: 4}.get(ctype)
    if bpp is None:
        raise ToolError("지원하지 않는 PNG 색 형식이에요.")
    raw = zlib.decompress(b"".join(idat))
    stride = w * bpp
    out = bytearray(w * h * 3)
    prev = bytearray(stride)
    p = 0
    for y in range(h):
        ft = raw[p]
        line = bytearray(raw[p + 1:p + 1 + stride])
        p += 1 + stride
        if ft == 1:
            for i in range(bpp, stride):
                line[i] = (line[i] + line[i - bpp]) & 255
        elif ft == 2:
            for i in range(stride):
                line[i] = (line[i] + prev[i]) & 255
        elif ft == 3:
            for i in range(stride):
                left = line[i - bpp] if i >= bpp else 0
                line[i] = (line[i] + ((left + prev[i]) >> 1)) & 255
        elif ft == 4:
            for i in range(stride):
                a = line[i - bpp] if i >= bpp else 0
                b = prev[i]
                c = prev[i - bpp] if i >= bpp else 0
                pa, pb, pc = abs(b - c), abs(a - c), abs(a + b - 2 * c)
                pr = a if (pa <= pb and pa <= pc) else (b if pb <= pc else c)
                line[i] = (line[i] + pr) & 255
        o = y * w * 3
        for x in range(w):
            if ctype == 2:
                r, g, b_ = line[x * 3:x * 3 + 3]
                a = 255
            elif ctype == 6:
                r, g, b_, a = line[x * 4:x * 4 + 4]
            elif ctype == 0:
                r = g = b_ = line[x]
                a = 255
            elif ctype == 4:
                r = g = b_ = line[x * 2]
                a = line[x * 2 + 1]
            else:
                idx = line[x]
                r, g, b_ = plte[idx * 3:idx * 3 + 3]
                a = trns[idx] if trns and idx < len(trns) else 255
            if a < 255:  # composite on white
                r = (r * a + 255 * (255 - a)) // 255
                g = (g * a + 255 * (255 - a)) // 255
                b_ = (b_ * a + 255 * (255 - a)) // 255
            out[o + x * 3:o + x * 3 + 3] = bytes((r, g, b_))
        prev = line
    return w, h, out


def png_write(path, w, h, pixels, channels):
    def chunk(t, d):
        c = struct.pack(">I", len(d)) + t + d
        return c + struct.pack(">I", zlib.crc32(t + d) & 0xFFFFFFFF)
    ctype = {1: 0, 3: 2}[channels]
    stride = w * channels
    raw = bytearray()
    for y in range(h):
        raw.append(0)
        raw += pixels[y * stride:(y + 1) * stride]
    os.makedirs(os.path.dirname(path) or ".", exist_ok=True)
    with open(path, "wb") as f:
        f.write(b"\x89PNG\r\n\x1a\n")
        f.write(chunk(b"IHDR", struct.pack(">IIBBBBB", w, h, 8, ctype, 0, 0, 0)))
        f.write(chunk(b"IDAT", zlib.compress(bytes(raw), 6)))
        f.write(chunk(b"IEND", b""))


def region_mask(w, h, regions, feather=0):
    """1-channel mask, 255 inside any region. Regions use pixels or 0..1 fractions."""
    m = bytearray(w * h)

    def px(v, full):  # 0..1 = fraction of the side, larger = pixels
        v = float(v)
        return int(round(v * full)) if v <= 1.0 else int(round(v))

    for r in regions:
        shape = r.get("shape", "rect")
        x0, y0 = px(r["x"], w), px(r["y"], h)
        rw, rh = px(r["w"], w), px(r["h"], h)
        pad = int(r.get("pad", feather))
        x0, y0, x1, y1 = max(0, x0 - pad), max(0, y0 - pad), min(w, x0 + rw + pad), min(h, y0 + rh + pad)
        cx, cy = (x0 + x1) / 2.0, (y0 + y1) / 2.0
        ax, ay = max(1.0, (x1 - x0) / 2.0), max(1.0, (y1 - y0) / 2.0)
        for y in range(y0, y1):
            row = y * w
            if shape == "ellipse":
                dy = (y + 0.5 - cy) / ay
                if abs(dy) > 1:
                    continue
                half = ax * (1 - dy * dy) ** 0.5
                xa, xb = max(x0, int(cx - half)), min(x1, int(cx + half) + 1)
            else:
                xa, xb = x0, x1
            m[row + xa:row + xb] = b"\xff" * (xb - xa)
    return m


# ------------------------------------------------------------------- tools

def t_status(a):
    k = api_key()
    lines = [
        f"PixAI Studio MCP {SERVER_VERSION}",
        "API 키: " + ("있음 (생성 도구 사용 가능)" if k else "없음 → 무료 모드: 검색·사이즈·팔레트·마스크 도구와 dry run(웹 입력값 출력)만 동작"),
        "작업 폴더(상대 경로 기준): " + os.getcwd(),
        "",
        "공식 모델 (modelVersionId):",
    ]
    for mid, name in MODEL_NAMES.items():
        lines.append(f"  {name}: {mid}")
    lines += [
        "",
        "기능별 모델 제약 (openapi 2026-11-23 기준):",
        "  contextImages(레퍼런스 1~3장) · colorPalette → Tsubaki.3 전용",
        "  mode(lite/standard/pro/ultra) → Tsubaki.2·3 전용 / sampling(steps·cfg·sampler) → SDXL 전용",
        "  batchSize 1 또는 4 · 대기 작업 최대 10개 · 폴링 1.5초 이상 간격",
        "  promptHelper는 켜면 추가 과금 → 이 서버 기본값은 disable",
        "  API 미지원: Reference Pro, Edit Pro/Lite, Handfix·Change Emotion·Background Remover 등 Enhance 도구, LoRA 학습 (웹에서만)",
    ]
    return "\n".join(lines)


def t_search_models(a):
    q = {
        "usageType": a.get("usage_type", "ALL"),
        "keyword": a.get("keyword"),
        "loraBaseModelTypes": a.get("lora_base_model_types"),
        "baseModelIds": a.get("base_model_ids"),
        "baseModelType": a.get("base_model_type"),
        "permittedUse": a.get("permitted_use"),
        "source": a.get("source"),
        "postedWithin": a.get("posted_within"),
        "size": a.get("size", 10),
        "offset": a.get("offset"),
    }
    res = api("GET", "/generation-model/search", query=q)
    rows = []
    for m in res.get("data", []):
        v = m.get("latestAvailableVersion") or {}
        trig = (v.get("extra") or {}).get("triggerWords") or ""
        rows.append(
            f"- {m.get('title')} | type {m.get('type')} | 사용권 {m.get('permittedUse', '?')}"
            f" | 버전ID(생성에 사용) {m.get('latestAvailableVersionId')} | 모델ID {m.get('id')}"
            + (f" | LoRA 베이스 {','.join(m.get('loraBaseModelTypes') or [])}" if m.get("loraBaseModelTypes") else "")
            + (f" | 트리거 '{trig[:120]}'" if trig else "")
        )
    head = "API 키 없이 검색: 콘텐츠 필터가 더 엄격해요.\n" if not api_key() else ""
    return head + ("\n".join(rows) or "결과 없음") + f"\nhasMore: {res.get('hasMore')}" + \
        "\n⚠ 상업 이용은 permittedUse=COMMERCIAL이고, 기존 작품 캐릭터/작가 화풍 LoRA가 아닌 것만 쓰세요."


def t_model_version(a):
    return json.dumps(api("GET", f"/generation-model-version/{a['version_id']}"), ensure_ascii=False, indent=1)


def t_size_config(a):
    mid = resolve_model(a.get("model"))
    res = api("GET", f"/generation-model/{mid}/size-config", auth=False)
    out = [f"{MODEL_NAMES.get(mid, mid)} 허용 크기:"]
    for r in res.get("ranges", []):
        out.append(f"- {r.get('name')}: 가로 {r.get('minWidth')}~{r.get('maxWidth')}, 세로 {r.get('minHeight')}~{r.get('maxHeight')}, step {r.get('step')} [{r.get('accessStatus')}]")
        ps = r.get("presets") or []
        if ps:
            out.append("  프리셋: " + ", ".join(f"{p.get('ratioLabel')} {p.get('width')}×{p.get('height')}{'(멤버)' if p.get('accessStatus') == 'membership_required' else ''}" for p in ps))
    return "\n".join(out)


def t_palettes(a):
    res = api("GET", "/color-palettes/presets", query={"lang": a.get("lang", "ko")})
    out = []
    for p in res.get("palettes", []):
        parts = []
        for k in ("overall", "background", "character"):
            cs = (p.get("palette") or {}).get(k)
            if cs:
                parts.append(k + "=" + " ".join(f"{c['hex']}:{c['ratio']}" for c in cs.get("colors", [])))
        out.append(f"- id {p.get('id')} '{p.get('name')}': " + " | ".join(parts))
    return "\n".join(out) or "프리셋 없음"


def t_inpaint_constraints(a):
    return json.dumps(api("GET", "/gen-task/inpaint/constraints", query={"modelPreset": a.get("model_preset", "v1")}, auth=False),
                      ensure_ascii=False, indent=1)


def t_make_mask(a):
    base = resolve_path(a["base_image"])
    regions = a.get("regions") or []
    if not regions:
        raise ToolError("regions가 비었어요. 예: [{\"shape\":\"rect\",\"x\":0.3,\"y\":0.1,\"w\":0.4,\"h\":0.3}]")
    out_dir = resolve_path(a.get("out_dir") or os.path.dirname(base))
    stem = os.path.splitext(os.path.basename(base))[0]
    w, h, rgb = png_read_rgb(base)
    m = region_mask(w, h, regions, int(a.get("feather_px", 8)))
    masked = bytearray(rgb)
    for i in range(w * h):
        if m[i]:
            masked[i * 3:i * 3 + 3] = b"\x80\x80\x80"
    mp = os.path.join(out_dir, f"{stem}_mask.png")
    gp = os.path.join(out_dir, f"{stem}_masked.png")
    png_write(mp, w, h, m, 1)
    png_write(gp, w, h, masked, 3)
    cov = sum(1 for v in m if v) * 100.0 / (w * h)
    return (f"원본 {w}×{h}, 마스크 영역 {cov:.1f}%\n마스크: {mp}\n회색 칠한 원본: {gp}\n"
            "→ pixai_inpaint에 base_image=원본, mask=마스크, masked_image=회색본 으로 넘기세요. "
            "웹에서는 Edit 탭 Mask 브러시로 같은 영역을 칠하면 돼요.")


def t_outpaint_canvas(a):
    base = resolve_path(a["base_image"])
    w, h, rgb = png_read_rgb(base)
    L, T, R, B = (int(a.get(k, 0)) for k in ("left", "top", "right", "bottom"))
    if a.get("target_width") or a.get("target_height"):
        tw, th = int(a.get("target_width") or w), int(a.get("target_height") or h)
        anchor = a.get("anchor", "center")
        ex, ey = max(0, tw - w), max(0, th - h)
        L = 0 if "left" in anchor else (ex if "right" in anchor else ex // 2)
        T = 0 if "top" in anchor else (ey if "bottom" in anchor else ey // 2)
        R, B = ex - L, ey - T
    W, H = w + L + R, h + T + B
    if W == w and H == h:
        raise ToolError("늘릴 여백이 0이에요. left/top/right/bottom 또는 target_width/height를 주세요.")
    canvas = bytearray(b"\xff" * (W * H * 3))
    mask = bytearray(b"\xff" * (W * H))
    for y in range(h):
        o = ((y + T) * W + L) * 3
        canvas[o:o + w * 3] = rgb[y * w * 3:(y + 1) * w * 3]
        mo = (y + T) * W + L
        mask[mo:mo + w] = b"\x00" * w
    keep = int(a.get("overlap_px", 16))  # let the model blend a thin seam
    if keep > 0:
        k = min(keep, w // 4, h // 4)
        bands = []  # (x0, y0, x1, y1) strips inside the original next to each grown side
        if L:
            bands.append((L, T, L + k, T + h))
        if R:
            bands.append((L + w - k, T, L + w, T + h))
        if T:
            bands.append((L, T, L + w, T + k))
        if B:
            bands.append((L, T + h - k, L + w, T + h))
        for x0, y0, x1, y1 in bands:
            for y in range(y0, y1):
                mask[y * W + x0:y * W + x1] = b"\xff" * (x1 - x0)
    masked = bytearray(canvas)
    for i in range(W * H):
        if mask[i]:
            masked[i * 3:i * 3 + 3] = b"\x80\x80\x80"
    out_dir = resolve_path(a.get("out_dir") or os.path.dirname(base))
    stem = os.path.splitext(os.path.basename(base))[0]
    cp, mp, gp = (os.path.join(out_dir, f"{stem}_out{s}.png") for s in ("canvas", "mask", "masked"))
    png_write(cp, W, H, canvas, 3)
    png_write(mp, W, H, mask, 1)
    png_write(gp, W, H, masked, 3)
    warn = ""
    if not (512 <= W <= 2048 and 512 <= H <= 2048) or W % 32 or H % 32 or W * H > 4194304:
        warn = "⚠ 인페인트 v1 제한(가로세로 512~2048, 32의 배수, 419만 화소 이하)을 벗어나요. target 크기를 조정하세요.\n"
    return warn + (f"{w}×{h} → {W}×{H} (왼 {L}, 위 {T}, 오른 {R}, 아래 {B})\n캔버스: {cp}\n마스크: {mp}\n회색본: {gp}\n"
            "→ pixai_inpaint(fill_type='outpaint', base_image=캔버스, mask=마스크, masked_image=회색본). "
            "pixai_inpaint_constraints의 최대 크기를 넘지 않는지 확인하세요.")


def build_image_body(a, notes, upload=True):
    mid = resolve_model(a.get("model"))
    body = {"modelVersionId": mid, "prompt": a["prompt"]}
    if a.get("negative_prompt"):
        body["negativePrompt"] = a["negative_prompt"]
    if a.get("width") or a.get("height"):
        body["width"], body["height"] = int(a["width"]), int(a["height"])
    else:
        body["aspectRatio"] = a.get("aspect_ratio", "1:1")
        if a.get("size"):
            body["size"] = a["size"]
    if a.get("mode"):
        if mid not in DIT_MODELS:
            notes.append("⚠ mode는 Tsubaki.2·3 전용이라 뺐어요.")
        else:
            body["mode"] = a["mode"]
    if a.get("style_preset"):
        body["style"] = {"type": "preset", "key": a["style_preset"]}
    elif a.get("style_custom"):
        body["style"] = {"type": "custom", "custom": a["style_custom"]}
    if a.get("loras"):
        body["loras"] = [{k: v for k, v in (("modelId", str(l["version_id"])), ("weight", l.get("weight", 0.7)),
                                            ("triggerWords", l.get("trigger_words"))) if v is not None} for l in a["loras"]]
        tot = sum(float(l.get("weight", 0.7)) for l in a["loras"])
        if tot >= 1.2:
            notes.append(f"⚠ LoRA 가중치 합 {tot:.2f} — 공식 가이드는 1.2 미만 권장 (넘으면 얼룩·노이즈).")
    refs = a.get("reference_images") or []
    ref_labels = []
    if refs:
        if mid != TSUBAKI3:
            raise ToolError("reference_images(contextImages)는 Tsubaki.3 전용이에요. model을 tsubaki3로 바꾸세요.")
        if len(refs) > 3:
            raise ToolError("레퍼런스는 최대 3장이에요.")
        for r in refs:
            ref_labels.append(str(r))
            if looks_like_path(r):
                p = resolve_path(r)
                if os.path.isfile(p):
                    rw, rh = image_size(p)
                    if rw >= 4000 or rh >= 4000:
                        raise ToolError(f"레퍼런스는 가로세로 4000px 미만이어야 해요: {p} ({rw}×{rh})")
        if upload:
            body["contextImages"] = [to_media_id(r, a.get("ephemeral_uploads", True), notes) for r in refs]
        else:
            body["contextImages"] = ["<업로드 예정: %s>" % r for r in refs]
        if body.get("loras"):
            notes.append("⚠ 웹 UI에서는 Tsubaki.3 다중 레퍼런스와 LoRA를 같이 쓸 수 없어요. API도 거부할 수 있어요.")
    pal = a.get("color_palette")
    if pal:
        if mid != TSUBAKI3:
            raise ToolError("color_palette는 Tsubaki.3 전용이에요.")
        if pal.get("preset"):
            presets = api("GET", "/color-palettes/presets", query={"lang": "ko"}).get("palettes", [])
            hit = next((p for p in presets if str(p.get("id")) == str(pal["preset"]) or p.get("name") == pal["preset"]), None)
            if not hit:
                raise ToolError("팔레트 프리셋을 못 찾았어요. pixai_color_palettes로 id를 확인하세요.")
            hit = dict(hit)
            hit.pop("coverUrl", None)
            hit["source"] = "preset"
            body["colorPalette"] = hit
        else:
            palette = {}
            for part in ("overall", "background", "character"):
                if pal.get(part):
                    palette[part] = {"colors": [{"hex": c["hex"], "ratio": float(c["ratio"])} for c in pal[part]]}
            if not (palette.get("overall") or palette.get("background")):
                raise ToolError("커스텀 팔레트에는 overall 또는 background가 필요해요.")
            stamp = _dt.datetime.now(_dt.timezone.utc).isoformat().replace("+00:00", "Z")
            body["colorPalette"] = {"id": "custom", "name": pal.get("name", "custom"), "palette": palette,
                                    "createdAt": stamp, "updatedAt": stamp, "source": "user"}
    if a.get("seed") is not None:
        body["seed"] = int(a["seed"])
    body["batchSize"] = int(a.get("batch_size", 4))
    if a.get("sampling"):
        if mid in DIT_MODELS:
            notes.append("⚠ Tsubaki 계열은 sampling을 거부해서 뺐어요.")
        else:
            s = a["sampling"]
            body["sampling"] = {k2: s[k1] for k1, k2 in (("method", "method"), ("steps", "steps"), ("cfg_scale", "cfgScale")) if k1 in s}
    body["promptHelper"] = a.get("prompt_helper", "disable")
    if a.get("callback_url"):
        body["callbackUrl"] = a["callback_url"]
    return body, ref_labels


def t_generate(a):
    notes = []
    dry = bool(a.get("dry_run")) or not api_key()
    body, ref_labels = build_image_body(a, notes, upload=not dry)
    if dry:
        head = NO_KEY_MSG if not api_key() else "dry_run: 보내지 않았어요."
        return "\n\n".join(x for x in [head, "\n".join(notes), web_recipe(body, ref_labels),
                                        "[API 요청 본문]\n" + json.dumps(body, ensure_ascii=False, indent=1)] if x)
    task = api("POST", "/image/create", body)
    lines, blocks = finish(task, a, body, a.get("file_prefix") or "img", notes)
    return {"text": "\n".join(lines), "images": blocks}


def t_get_task(a):
    require_key()
    task = api("GET", f"/task/{a['task_id']}", query={"with_parameters": "true" if a.get("with_parameters") else None})
    lines = [f"상태 {task.get('status')} · 종류 {task.get('taskKind')} · 크레딧 {task.get('paidQuota', '?')}"]
    blocks = []
    if task.get("status") == "completed" and a.get("download", True):
        files, blocks, _ = collect_outputs(task, a.get("save_dir") or "pixai_out", a.get("file_prefix") or "task", a.get("preview", True))
        lines.append("저장: \n" + "\n".join("  " + f for f in files))
    elif task.get("status") == "failed":
        lines.append("실패: " + str((task.get("taskStatusMsgI18n") or {}).get("defaultMessage")))
    lines.append(json.dumps({k: task.get(k) for k in ("id", "outputs", "parameters") if task.get(k)}, ensure_ascii=False)[:3000])
    return {"text": "\n".join(lines), "images": blocks}


def t_upload(a):
    mid, cached = upload_file(a["path"], ephemeral=a.get("ephemeral", True), use_cache=not a.get("force", False))
    return f"media ID: {mid}" + (" (6시간 캐시에서 재사용)" if cached else "") + \
        "\n→ reference_images, pixai_inpaint, pixai_image_to_video 등에 그대로 넘길 수 있어요."


def t_inpaint(a):
    notes = []
    body = {"modelPreset": a.get("model_preset", "v1"), "fillType": a.get("fill_type", "inpaint"),
            "prompt": a.get("prompt", ""), "promptHelper": a.get("prompt_helper", "disable")}
    has_mask = bool(a.get("mask")) or bool(a.get("masked_image"))
    if has_mask and not (a.get("mask") and a.get("masked_image")):
        raise ToolError("mask와 masked_image는 같이 보내야 해요. pixai_make_mask가 둘 다 만들어 줘요.")
    for k in ("strength", "seed"):
        if a.get(k) is not None:
            body[k] = a[k]
    if a.get("sdedit_preset"):
        body["sdeditPreset"] = a["sdedit_preset"]
    if a.get("color_correction") is not None:
        body["sdedit"] = {"colorCorrection": bool(a["color_correction"])}
    if not api_key() or a.get("dry_run"):
        body["baseImageMediaId"] = f"<{a['base_image']}>"
        if has_mask:
            body["maskMediaId"], body["maskedImageMediaId"] = f"<{a['mask']}>", f"<{a['masked_image']}>"
        return (NO_KEY_MSG if not api_key() else "dry_run") + \
            "\n\n[웹에서] 이미지 편집 탭에 원본을 올리고 Mask 브러시로 같은 영역을 칠한 뒤 프롬프트를 넣고 생성 (Strength ≈ " + \
            str(a.get("strength", "기본")) + ")\n\n" + json.dumps(body, ensure_ascii=False, indent=1)
    eph = a.get("ephemeral_uploads", True)
    body["baseImageMediaId"] = to_media_id(a["base_image"], eph, notes)
    if has_mask:
        body["maskMediaId"] = to_media_id(a["mask"], eph, notes)
        body["maskedImageMediaId"] = to_media_id(a["masked_image"], eph, notes)
    task = api("POST", "/gen-task/inpaint", body)
    lines, blocks = finish(task, a, body, a.get("file_prefix") or body["fillType"], notes)
    return {"text": "\n".join(lines), "images": blocks}


def t_i2v(a):
    body = {"model": a.get("model", "tbkv1.0.1"), "duration": int(a.get("duration", 5)),
            "mode": a.get("mode", "basic"), "generateAudio": bool(a.get("generate_audio", False))}
    if a.get("prompt"):
        body["prompt"] = a["prompt"]
    if a.get("audio_language"):
        body["audioLanguage"] = a["audio_language"]
    if not api_key() or a.get("dry_run"):
        return (NO_KEY_MSG if not api_key() else "dry_run") + "\n(영상 생성은 웹에서도 멤버 전용이에요.)\n" + json.dumps(body, ensure_ascii=False, indent=1)
    notes = []
    body["firstFrameMediaId"] = to_media_id(a["first_frame"], a.get("ephemeral_uploads", True), notes)
    if a.get("loop"):
        body["lastFrameMediaId"] = body["firstFrameMediaId"]
    elif a.get("last_frame"):
        body["lastFrameMediaId"] = to_media_id(a["last_frame"], a.get("ephemeral_uploads", True), notes)
    task = api("POST", "/frame-video/create", body)
    lines, blocks = finish(task, a, body, a.get("file_prefix") or "video", notes)
    return {"text": "\n".join(lines), "images": blocks}


def t_ref_video(a):
    body = {"model": a.get("model", "tbkv1.0.1"), "duration": int(a.get("duration", 5)),
            "ratio": a.get("ratio", "adaptive"), "generateAudio": bool(a.get("generate_audio", False))}
    for k_in, k_out in (("prompt", "prompt"), ("mode", "mode"), ("audio_language", "audioLanguage")):
        if a.get(k_in):
            body[k_out] = a[k_in]
    if not api_key() or a.get("dry_run"):
        return (NO_KEY_MSG if not api_key() else "dry_run") + "\n" + json.dumps(body, ensure_ascii=False, indent=1)
    notes = []
    eph = a.get("ephemeral_uploads", True)
    body["referenceImageMediaIds"] = [to_media_id(x, eph, notes) for x in a.get("reference_images") or []]
    body["referenceAudioMediaIds"] = [to_media_id(x, eph, notes) for x in a.get("reference_audio") or []]
    task = api("POST", "/reference-video/create", body)
    lines, blocks = finish(task, a, body, a.get("file_prefix") or "refvideo", notes)
    return {"text": "\n".join(lines), "images": blocks}


# ----------------------------------------------------------- tool schemas

S = lambda **kw: dict(kw)  # noqa: E731
STR, INT, NUM, BOOL = {"type": "string"}, {"type": "integer"}, {"type": "number"}, {"type": "boolean"}
COMMON_OUT = {
    "wait": S(type="boolean", description="끝날 때까지 기다렸다가 내려받기 (기본 true)"),
    "max_wait_seconds": S(type="integer", description="최대 대기 초 (이미지 300, 영상 900 기본)"),
    "save_dir": S(type="string", description="결과 저장 폴더. 상대 경로는 프로젝트 기준. 예: Art/Characters/Colstin/pixai"),
    "file_prefix": S(type="string", description="파일 이름 앞부분. 예: colstin_sd_idle"),
    "preview": S(type="boolean", description="썸네일을 대화에 같이 보여 주기 (기본 true)"),
    "ephemeral_uploads": S(type="boolean", description="로컬 파일 업로드를 비공개 임시 파일로 (기본 true, 미공개 캐릭터 보호)"),
    "dry_run": S(type="boolean", description="보내지 않고 요청 본문과 웹 입력값만 출력"),
}

TOOLS = [
    ("pixai_status", "API 키 유무, 공식 모델 ID, 모델별 기능 제약을 보여 줘요. 처음에 한 번 호출하세요.", {}, [], t_status),
    ("pixai_search_models",
     "PixAI 모델 마켓에서 베이스 모델이나 LoRA를 검색해요 (키 없이도 동작). 결과의 '버전ID'를 생성에 써요.",
     {"usage_type": S(type="string", enum=["ALL", "MODEL", "LORA"]), "keyword": STR,
      "lora_base_model_types": S(type="string", description="LORA 검색 시 베이스 타입, 예: SDXL_MODEL, MMDIT26B_MODEL"),
      "base_model_ids": STR, "base_model_type": STR,
      "permitted_use": S(type="string", enum=["COMMERCIAL", "PERSONAL"], description="상업 게임이면 COMMERCIAL"),
      "source": S(type="string", enum=["ANY", "PIXAI", "EXTERNAL"]),
      "posted_within": S(type="string", enum=["today", "this-week", "this-month"]),
      "size": INT, "offset": INT}, [], t_search_models),
    ("pixai_get_model_version", "모델/LoRA 버전 하나의 상세 (트리거 단어, 베이스 모델, 상태).",
     {"version_id": STR}, ["version_id"], t_model_version),
    ("pixai_size_config", "모델이 받는 정확한 width/height 범위와 프리셋 (키 없이 동작). 카드 원화 1400×2000 같은 커스텀 크기 전에 확인.",
     {"model": S(type="string", description="tsubaki3 / tsubaki2 / haruka2 / hoshino2 또는 버전 ID")}, [], t_size_config),
    ("pixai_color_palettes", "Tsubaki.3 공식 컬러 팔레트 프리셋 목록.", {"lang": S(type="string", enum=["ko", "en", "ja"])}, [], t_palettes),
    ("pixai_inpaint_constraints", "인페인트 프리셋의 크기 제한과 redraw(sdedit) 프리셋 이름 (키 없이 동작).",
     {"model_preset": STR}, [], t_inpaint_constraints),
    ("pixai_make_mask",
     "로컬 PNG에서 인페인트용 마스크(흰=다시 그림)와 회색(#808080) 칠한 원본을 만들어요 (키 없이 동작, 8비트 PNG). "
     "영역은 픽셀 또는 0~1 비율. 손 수정, 표정만 바꾸기, 소품 교체에 사용.",
     {"base_image": STR,
      "regions": S(type="array", items=S(type="object", properties={
          "shape": S(type="string", enum=["rect", "ellipse"]), "x": NUM, "y": NUM, "w": NUM, "h": NUM,
          "pad": S(type="integer", description="이 영역만 따로 넓힐 px")}, required=["x", "y", "w", "h"])),
      "feather_px": S(type="integer", description="영역을 넓히는 여유 px (기본 8, 경계가 자연스럽게)"),
      "out_dir": STR}, ["base_image", "regions"], t_make_mask),
    ("pixai_outpaint_canvas",
     "로컬 PNG를 흰 캔버스에 놓고 새로 그릴 영역 마스크를 만들어요 (키 없이 동작). 세로 스탠딩 → 가로 배너/컷인 16:9 확장 등.",
     {"base_image": STR, "left": INT, "top": INT, "right": INT, "bottom": INT,
      "target_width": INT, "target_height": INT,
      "anchor": S(type="string", description="target 크기 사용 시 원본 위치: center, left, right, top, bottom, top-left ..."),
      "overlap_px": S(type="integer", description="이음새를 자연스럽게 다시 그릴 겹침 px (기본 16)"), "out_dir": STR},
     ["base_image"], t_outpaint_canvas),
    ("pixai_generate_image",
     "이미지 생성 (POST /v2/image/create). 키가 없으면 자동으로 dry run이 되어 웹에서 똑같이 입력할 설정을 돌려줘요. "
     "reference_images(최대 3, Tsubaki.3 전용)는 로컬 경로나 media ID — 경로는 자동 업로드. 프롬프트에서 image1/image2/image3으로 지칭. "
     "결과는 save_dir에 내려받고 pixai_log.jsonl에 모델·시드·레퍼런스를 기록해요.",
     dict({
         "prompt": S(type="string", description="Tsubaki는 영어 자연어 문장, SDXL은 태그"),
         "negative_prompt": STR,
         "model": S(type="string", description="tsubaki3(기본) / tsubaki2 / haruka2 / hoshino2 / 버전 ID"),
         "aspect_ratio": S(type="string", enum=ASPECTS),
         "size": S(type="string", enum=["1k", "1.5k"]),
         "width": INT, "height": INT,
         "mode": S(type="string", enum=["lite", "standard", "pro", "ultra"]),
         "style_preset": S(type="string", enum=STYLE_PRESETS),
         "style_custom": STR,
         "reference_images": S(type="array", items=STR, maxItems=3),
         "loras": S(type="array", items=S(type="object", properties={
             "version_id": STR, "weight": NUM, "trigger_words": STR}, required=["version_id"])),
         "color_palette": S(type="object", description="{preset: id} 또는 {overall:[{hex,ratio}], background:[...], character:[...]} (Tsubaki.3 전용)",
                            properties={"preset": STR, "name": STR,
                                        "overall": S(type="array", items=S(type="object", properties={"hex": STR, "ratio": NUM})),
                                        "background": S(type="array", items=S(type="object", properties={"hex": STR, "ratio": NUM})),
                                        "character": S(type="array", items=S(type="object", properties={"hex": STR, "ratio": NUM}))}),
         "seed": INT,
         "batch_size": S(type="integer", enum=[1, 4], description="기본 4 (4장 = 2장 값)"),
         "sampling": S(type="object", description="SDXL 전용", properties={"method": STR, "steps": INT, "cfg_scale": NUM}),
         "prompt_helper": S(type="string", enum=["enable", "disable", "low", "medium"], description="기본 disable (켜면 추가 과금)"),
         "callback_url": STR,
     }, **COMMON_OUT), ["prompt"], t_generate),
    ("pixai_get_task", "작업 상태 확인, 끝났으면 내려받기.",
     {"task_id": STR, "download": BOOL, "save_dir": STR, "file_prefix": STR, "preview": BOOL, "with_parameters": BOOL},
     ["task_id"], t_get_task),
    ("pixai_upload_image", "로컬 이미지/오디오를 올려 media ID를 받아요 (같은 파일은 6시간 캐시).",
     {"path": STR, "ephemeral": S(type="boolean", description="비공개 임시 파일 (기본 true)"), "force": BOOL}, ["path"], t_upload),
    ("pixai_inpaint",
     "인페인트(마스크 영역 다시 그리기) / 아웃페인트(바깥 확장) / 리드로우(마스크 없이 전체를 strength만큼). "
     "mask·masked_image는 pixai_make_mask 또는 pixai_outpaint_canvas가 만든 파일을 넘기세요.",
     dict({"base_image": STR, "mask": STR, "masked_image": STR,
           "fill_type": S(type="string", enum=["inpaint", "outpaint"]),
           "prompt": STR, "strength": S(type="number", description="0~1, 낮을수록 원본 유지. 0.1~0.3 미세 수정, 0.3~0.5 부분 개선"),
           "seed": INT, "sdedit_preset": STR, "color_correction": BOOL,
           "model_preset": S(type="string", description="기본 v1"),
           "prompt_helper": S(type="string", enum=["enable", "disable", "low", "medium"])}, **COMMON_OUT),
     ["base_image"], t_inpaint),
    ("pixai_image_to_video", "정지 이미지를 영상으로 (Tsubaki 영상 모델, 멤버 전용). loop=true면 첫 프레임으로 끝나 반복용 대기 모션 참고에 좋아요.",
     dict({"first_frame": STR, "last_frame": STR, "loop": BOOL, "prompt": STR,
           "model": S(type="string", enum=["tbkv1.0.1", "tbkv1.0"]),
           "duration": S(type="integer", minimum=5, maximum=15),
           "mode": S(type="string", enum=["basic", "professional"]),
           "generate_audio": S(type="boolean", description="기본 false"),
           "audio_language": S(type="string", enum=["none", "chinese", "english", "japanese", "korean"])}, **COMMON_OUT),
     ["first_frame"], t_i2v),
    ("pixai_reference_video", "레퍼런스 이미지(와 오디오)로 짧은 영상 생성. 트레일러·타이틀 모션용.",
     dict({"reference_images": S(type="array", items=STR), "reference_audio": S(type="array", items=STR),
           "prompt": STR, "model": S(type="string", enum=["tbkv1.0.1", "tbkv1.0", "v4.0", "v4.0.1", "v4.0.3", "v3.3"]),
           "duration": INT, "ratio": S(type="string", enum=["adaptive", "1:1", "2:3", "3:2", "3:4", "4:3", "9:16", "16:9", "21:9"]),
           "mode": S(type="string", enum=["basic", "professional"]), "generate_audio": BOOL,
           "audio_language": S(type="string", enum=["none", "chinese", "english", "japanese", "korean"])}, **COMMON_OUT),
     ["reference_images"], t_ref_video),
]

TOOL_MAP = {t[0]: t for t in TOOLS}


def tool_list():
    out = []
    for name, desc, props, req, _ in TOOLS:
        out.append({"name": name, "description": desc,
                    "inputSchema": {"type": "object", "properties": props, "required": req}})
    return out


def call_tool(name, args):
    t = TOOL_MAP.get(name)
    if not t:
        return {"content": [{"type": "text", "text": f"알 수 없는 도구: {name}"}], "isError": True}
    try:
        res = t[4](args or {})
        if isinstance(res, dict):
            content = [{"type": "text", "text": res.get("text", "")}] + list(res.get("images") or [])
        else:
            content = [{"type": "text", "text": str(res)}]
        return {"content": content, "isError": False}
    except ApiError as e:
        return {"content": [{"type": "text", "text": e.explain()}], "isError": True}
    except ToolError as e:
        return {"content": [{"type": "text", "text": str(e)}], "isError": True}
    except KeyError as e:
        return {"content": [{"type": "text", "text": f"필수 값이 빠졌어요: {e}"}], "isError": True}
    except Exception as e:  # keep the server alive
        log(traceback.format_exc())
        return {"content": [{"type": "text", "text": f"내부 오류: {type(e).__name__}: {e}"}], "isError": True}


# ----------------------------------------------------------- JSON-RPC loop

def send(msg):
    sys.stdout.buffer.write((json.dumps(msg, ensure_ascii=False) + "\n").encode("utf-8"))
    sys.stdout.buffer.flush()


def handle(msg):
    mid, method, params = msg.get("id"), msg.get("method"), msg.get("params") or {}
    if method == "initialize":
        return {"protocolVersion": params.get("protocolVersion", "2025-06-18"),
                "capabilities": {"tools": {"listChanged": False}},
                "serverInfo": {"name": SERVER_NAME, "version": SERVER_VERSION},
                "instructions": "PixAI 이미지 생성 커넥터. 먼저 pixai_status로 키 유무를 확인하세요. "
                                "키가 없으면 생성 도구는 dry run으로 웹 입력값을 돌려줍니다."}
    if method == "tools/list":
        return {"tools": tool_list()}
    if method == "tools/call":
        return call_tool(params.get("name"), params.get("arguments"))
    if method == "ping":
        return {}
    if mid is not None:
        raise LookupError(method)
    return None


def main():
    for raw in sys.stdin.buffer:
        line = raw.decode("utf-8", "replace").strip()
        if not line:
            continue
        try:
            msg = json.loads(line)
        except ValueError:
            send({"jsonrpc": "2.0", "id": None, "error": {"code": -32700, "message": "parse error"}})
            continue
        if "method" not in msg:
            continue  # a response to something we never send
        try:
            result = handle(msg)
            if msg.get("id") is not None:
                send({"jsonrpc": "2.0", "id": msg["id"], "result": result})
        except LookupError as e:
            send({"jsonrpc": "2.0", "id": msg.get("id"), "error": {"code": -32601, "message": f"method not found: {e}"}})
        except Exception as e:
            log(traceback.format_exc())
            if msg.get("id") is not None:
                send({"jsonrpc": "2.0", "id": msg["id"], "error": {"code": -32603, "message": str(e)}})


if __name__ == "__main__":
    main()
