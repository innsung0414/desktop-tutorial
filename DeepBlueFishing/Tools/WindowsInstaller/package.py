"""Package the Unity Windows player with its per-user installer. Requires Python 3."""
import hashlib
import os
from pathlib import Path
import shutil
import subprocess
import tempfile
import urllib.request
import uuid
import xml.etree.ElementTree as ET
import zipfile

SOURCE = Path(__file__).resolve().parent
PROJECT = SOURCE.parents[1]
BUILDS = PROJECT / "Builds"
PLAYER = BUILDS / "Windows"
CACHE = PROJECT / "Library/WindowsInstaller"
WIX_SHA256 = "2c1888d5d1dba377fc7fa14444cf556963747ff9a0a289a3599cf09da03b9e2e"


def stable_guid(path):
    return str(uuid.uuid5(uuid.NAMESPACE_URL, "deepblue.fishing/" + path))


def key(path):
    return hashlib.sha256(path.encode()).hexdigest()[:22]


def wix_tools():
    archive = CACHE / "wix.zip"
    if not archive.exists():
        urllib.request.urlretrieve("https://github.com/wixtoolset/wix3/releases/download/wix3112rtm/wix311-binaries.zip", archive)
    if hashlib.sha256(archive.read_bytes()).hexdigest() != WIX_SHA256:
        raise ValueError("WiX archive checksum mismatch.")
    folder = CACHE / "wix3112"
    if not (folder / ".ready").exists():
        with zipfile.ZipFile(archive) as z:
            z.extractall(folder)
        (folder / ".ready").touch()
    return folder


def write_package(destination):
    add = ET.SubElement
    root = ET.Element("Wix", xmlns="http://schemas.microsoft.com/wix/2006/wi")
    product = add(root, "Product", Id="*", Name="Deep Blue", Language="1033", Version="1.0.1",
                  Manufacturer="Deep Blue", UpgradeCode=stable_guid("upgrade"))
    add(product, "Package", InstallerVersion="500", Compressed="yes", InstallScope="perUser",
        InstallPrivileges="limited", Platform="x64")
    add(product, "MajorUpgrade", AllowSameVersionUpgrades="yes", DowngradeErrorMessage="A newer version is installed.")
    add(product, "MediaTemplate", EmbedCab="yes")
    add(product, "Icon", Id="Fish.ico", SourceFile=str(SOURCE / "bundle.ico"))
    add(product, "Property", Id="ARPPRODUCTICON", Value="Fish.ico")
    target = add(product, "Directory", Id="TARGETDIR", Name="SourceDir")
    local = add(target, "Directory", Id="LocalAppDataFolder")
    programs = add(local, "Directory", Id="ProgramsDir", Name="Programs")
    directories = {".": add(programs, "Directory", Id="INSTALLDIR", Name="Deep Blue")}
    menu = add(target, "Directory", Id="ProgramMenuFolder")
    feature = add(product, "Feature", Id="Game", Title="Deep Blue", Level="1")

    def component(directory, path):
        ident = "C" + key(path)
        item = add(directory, "Component", Id=ident, Guid=stable_guid(path), Win64="yes")
        add(feature, "ComponentRef", Id=ident)
        add(item, "RegistryValue", Root="HKCU", Key=r"Software\Deep Blue\Installer", Name=ident,
            Value="1", Type="integer", KeyPath="yes")
        return item

    for file in sorted(PLAYER.rglob("*")):
        relative = file.relative_to(PLAYER)
        if any(name.endswith("_DoNotShip") for name in relative.parts):
            continue
        path = relative.as_posix()
        parent = directories[relative.parent.as_posix()]
        if file.is_dir():
            directories[path] = add(parent, "Directory", Id="D" + key(path), Name=file.name)
        else:
            add(component(parent, path), "File", Id="F" + key(path), Name=file.name, Source=str(file))
    add(component(menu, "shortcut"), "Shortcut", Id="StartGame", Name="Deep Blue",
        Target="[INSTALLDIR]Deep Blue.exe", WorkingDirectory="INSTALLDIR", Icon="Fish.ico")
    ET.ElementTree(root).write(destination, encoding="utf-8", xml_declaration=True)


def main():
    for required in ("Deep Blue.exe", "UnityPlayer.dll", "Deep Blue_Data/globalgamemanagers"):
        if not (PLAYER / required).is_file():
            raise FileNotFoundError(PLAYER / required)
    CACHE.mkdir(parents=True, exist_ok=True)
    wix = wix_tools()
    compiler = Path(os.environ["WINDIR"]) / "Microsoft.NET/Framework64/v4.0.30319/csc.exe"
    with tempfile.TemporaryDirectory(dir=CACHE) as stage:
        stage = Path(stage)
        write_package(stage / "game.wxs")
        for command in (
            [wix / "candle.exe", "-nologo", "game.wxs"],
            [wix / "light.exe", "-nologo", "-sval", "-spdb", "game.wixobj", "-out", "game.msi"],
            [compiler, "/nologo", "/target:winexe", "/platform:x64", "/win32icon:" + str(SOURCE / "bundle.ico"),
             "/win32manifest:" + str(SOURCE / "GameSetup.manifest"), "/resource:game.msi,DeepBlue.msi",
             "/out:DeepBlue-Setup-x64.exe", SOURCE / "GameSetup.cs"],
        ):
            subprocess.run(command, cwd=stage, check=True)
        os.replace(stage / "DeepBlue-Setup-x64.exe", BUILDS / "DeepBlue-Setup-x64.exe")


if __name__ == "__main__":
    main()
