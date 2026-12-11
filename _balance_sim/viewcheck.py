# -*- coding: utf-8 -*-
"""Unity 없이 게임 스크립트(Assembly-CSharp)가 컴파일되는지 확인 (2026-12-04).
  python _balance_sim/viewcheck.py
Unity가 만들어 둔 Assembly-CSharp.csproj를 복사해서, 다른 프로젝트 참조 대신 Library/ScriptAssemblies의 DLL을 참조하게 하고
csproj에 아직 없는 새 .cs 파일(Scripts 아래, Editor 폴더 제외)을 더해 dotnet build. 결과물은 임시 폴더에만 생김.
에디터 스크립트(Editor 폴더)는 확인하지 못함 → Unity를 켜서 확인."""
import glob, io, os, re, subprocess, sys, tempfile
ROOT = os.path.join(os.path.dirname(os.path.dirname(os.path.abspath(__file__))), "MakeADeakGame")
os.chdir(ROOT)
s = io.open("Assembly-CSharp.csproj", encoding="utf-8-sig").read()
s = re.sub(r"<ProjectReference[^>]*/>\s*", "", s)
s = re.sub(r"<ProjectReference.*?</ProjectReference>\s*", "", s, flags=re.S)
refs = "".join('<Reference Include="%s"><HintPath>%s</HintPath><Private>false</Private></Reference>' % (os.path.splitext(os.path.basename(d))[0], os.path.abspath(d))
               for d in glob.glob("Library/ScriptAssemblies/*.dll") if not os.path.basename(d).startswith("Assembly-CSharp"))
have = set(m.lower() for m in re.findall(r'<Compile Include="([^"]+)"', s))
new = [f for f in glob.glob("Assets/Scripts/**/*.cs", recursive=True)
       if f.replace("/", "\\").lower() not in have and (chr(92) + "editor" + chr(92)) not in f.replace("/", "\\").lower()]
extra = "".join('<Compile Include="%s" />' % f.replace("/", "\\") for f in new)
i = s.index("<Compile Include=")
s = s[:i] + extra + "</ItemGroup><ItemGroup>" + refs + "</ItemGroup><ItemGroup>" + s[i:]
PROJ = "_viewcheck_%d.csproj" % os.getpid()  # 여러 세션이 동시에 돌려도 서로 지우지 않게 (2026-12-09)
io.open(PROJ, "w", encoding="utf-8").write(s)
tmp = tempfile.mkdtemp(prefix="spc_viewcheck_")
try:
    r = subprocess.run(["dotnet", "build", PROJ, "-o", tmp + "/out", "-p:BaseIntermediateOutputPath=" + tmp + "/obj/", "--nologo", "-v", "q"],
                       capture_output=True, text=True, encoding="utf-8", errors="replace")
finally:
    os.remove(PROJ)
sys.stdout.reconfigure(encoding="utf-8")
errs = sorted(set(re.sub(r"\s*\[.*?\]\s*$", "", l) for l in r.stdout.splitlines() if "error" in l))
print("새 파일:", [os.path.basename(f) for f in new])
print("\n".join(errs) if errs else "오류 0")
sys.exit(1 if errs else 0)
