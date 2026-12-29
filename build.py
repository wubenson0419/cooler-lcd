#!/usr/bin/env python3
"""Build CoolerLCD.exe.  編譯 CoolerLCD.exe。

Windows:      python build.py
Linux/macOS:  python build.py --refs /path/to/.NETFramework/v4.8   (needs mono's mcs)

The first build downloads Microsoft's WebView2 SDK from nuget.org.
第一次編譯會從 nuget.org 下載微軟的 WebView2 SDK。
"""
import argparse, base64, gzip, hashlib, json, os, shutil, subprocess, sys, urllib.request, zipfile
from pathlib import Path

ROOT = Path(__file__).resolve().parent
OUT, WORK = ROOT / "out", ROOT / "build"
WEBVIEW2 = "1.0.4443.33"
# SHA-512 of the package as listed by nuget.org / nuget.org 公布的核對碼。換版本時要一起換
WEBVIEW2_SHA512 = ("88d0ce91b8921cd79f29564649972cea032ec8220077cef84cbfce2239105740"
                   "61e345590ded3c78117f0cd0350c05a7be742aa55c876e3d8b19d3f834aa7039")
LANGS = ["en", "zh-CN", "ja"]          # zh-TW is the source language / 原始碼就是繁體中文


def cs(text):
    return '"' + "".join(c if 32 <= ord(c) != 127 and c not in '"\\' else "\\u%04x" % ord(c) for c in text) + '"'


def languages():
    words = {l: json.loads((ROOT / "lang" / (l + ".json")).read_text(encoding="utf-8")) for l in LANGS}
    body = ",\n".join("    { %s, new Dictionary<string, string> {\n%s\n    } }" % (
        cs(l), ",\n".join("      { %s, %s }" % (cs(k), cs(v)) for k, v in d.items())) for l, d in words.items())
    (WORK / "lang.g.cs").write_text(
        "using System.Collections.Generic;\npublic static partial class L {\n"
        "  static readonly Dictionary<string, Dictionary<string, string>> Words = new Dictionary<string, Dictionary<string, string>> {\n"
        + body + "\n  };\n}\n", encoding="utf-8")
    return words


def page(words):
    ui = ROOT / "ui"
    html = (ui / "page.html").read_text(encoding="utf-8")
    for tag, value in {
        "CSS": (ui / "style.css").read_text(encoding="utf-8").strip(),
        "ICONS": json.dumps(json.loads((ui / "icons.json").read_text()), separators=(",", ":")),
        "ICON": "data:image/svg+xml;base64," + base64.b64encode((ui / "icon.svg").read_bytes()).decode(),
        "LANG": json.dumps(words, ensure_ascii=False, separators=(",", ":")).replace("<", "\\u003c"),
    }.items():
        html = html.replace("@@%s@@" % tag, value)
    (WORK / "index.html").write_text(html, encoding="utf-8")
    return html.encode("utf-8")


def webview2():
    pkg = WORK / ("webview2-%s.nupkg" % WEBVIEW2)
    if not pkg.exists():
        url = "https://api.nuget.org/v3-flatcontainer/microsoft.web.webview2/{0}/microsoft.web.webview2.{0}.nupkg".format(WEBVIEW2)
        print("Downloading", url)
        with urllib.request.urlopen(url) as r:
            data = r.read()
        if hashlib.sha512(data).hexdigest() != WEBVIEW2_SHA512:
            sys.exit("WebView2 package checksum mismatch, stopped / 下載的檔案和官方核對碼不一樣，已停止")
        pkg.write_bytes(data)
    wanted = {"Microsoft.Web.WebView2.Core": "lib/net462/Microsoft.Web.WebView2.Core.dll",
              "Microsoft.Web.WebView2.WinForms": "lib/net462/Microsoft.Web.WebView2.WinForms.dll"}
    for cpu in ("x86", "x64", "arm64"):
        wanted["loader-" + cpu] = "runtimes/win-%s/native/WebView2Loader.dll" % cpu
    parts = {}
    with zipfile.ZipFile(pkg) as z:
        for name, inside in wanted.items():
            parts[name] = z.read(inside)
    return parts


def main():
    ap = argparse.ArgumentParser(description=__doc__, formatter_class=argparse.RawDescriptionHelpFormatter)
    ap.add_argument("--refs", help=".NET Framework 4.8 reference assemblies (needed outside Windows)")
    args = ap.parse_args()
    OUT.mkdir(exist_ok=True)
    WORK.mkdir(exist_ok=True)

    parts = webview2()
    parts["page"] = page(languages())
    resources = ["-resource:%s,icon" % (ROOT / "assets" / "app.ico")]
    for pic in sorted((ROOT / "assets" / "samples").glob("*.jpg")):
        resources.append("-resource:%s,sample-%s" % (pic, pic.stem))
    for name, data in parts.items():
        (WORK / (name + ".gz")).write_bytes(gzip.compress(data, 9, mtime=0))
        resources.append("-resource:%s,%s" % (WORK / (name + ".gz"), name))
    refs = []
    for n in ("Core", "WinForms"):
        dll = WORK / ("Microsoft.Web.WebView2.%s.dll" % n)
        dll.write_bytes(parts["Microsoft.Web.WebView2." + n])
        refs.append(dll)

    if os.name == "nt" and not args.refs:
        fx = Path(os.environ["WINDIR"]) / "Microsoft.NET" / "Framework64" / "v4.0.30319"
        cc = [str(fx / "csc.exe"), "-nologo", "-utf8output"]
        system = lambda n: n + ".dll"
    else:
        if not args.refs or not shutil.which("mcs"):
            sys.exit("Need mono's mcs and --refs <.NET Framework 4.8 reference folder>")
        cc = ["mcs", "-nostdlib", "-noconfig", "-langversion:5"]
        system = lambda n: str(Path(args.refs) / (n + ".dll"))
    names = ["mscorlib", "System", "System.Core", "System.Drawing", "System.Windows.Forms", "System.Web.Extensions", "System.IO.Compression"]
    cmd = cc + ["-target:winexe", "-platform:anycpu", "-optimize+", "-codepage:65001", "-nowarn:0649,0169,0414",
                "-win32icon:%s" % (ROOT / "assets" / "app.ico"), "-out:%s" % (OUT / "CoolerLCD.exe")]
    cmd += resources + ["-r:" + system(n) for n in names] + ["-r:%s" % d for d in refs]
    cmd += [str(p) for p in sorted((ROOT / "src").glob("*.cs"))] + [str(WORK / "lang.g.cs")]
    subprocess.run(cmd, check=True)
    print("OK ->", OUT / "CoolerLCD.exe")


if __name__ == "__main__":
    main()
