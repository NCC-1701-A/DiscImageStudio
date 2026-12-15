#!/usr/bin/env python3
"""Linux rebuild of the verified Fluent Setup, preserving its data removal backend.

The original single-feature-MSI Windows builder remains separate and unchanged.
All inputs are copied; no installation or uninstallation is performed here.
"""
import argparse
import csv
import hashlib
import io
import json
import os
import re
from pathlib import Path
import shutil
import struct
import subprocess
import sys
import uuid
from xml.etree import ElementTree

BASE_SHA256 = "3d7199d075e4665f833879e99f0f33d17c212ff62f0e7545a0bd0693dfcec2f9"
BASE_PRODUCT = "{2735E561-C965-4EA0-AED5-3ADF4E86DE23}"
PREVIOUS_PRODUCT = "{A4EF97D3-5432-4E91-90C9-D5F6A36CBE33}"  # 11.1.9
PRODUCT = "{67581164-9D30-4B2D-81B6-37E32D8919A1}"  # 11.1.10
UPGRADE = "{E60A7740-6D50-4D8D-B05A-44D251BD7196}"
ARP_VERSION_ROW = "reg301A09BF76058E4ECB9A5D59BD119C80"  # Uninstall\DiscImageStudio DisplayVersion
ARP_SIZE_ROW = "regBC4A2592FF06AD48BEFFCF590AFD6B0D"  # Uninstall\DiscImageStudio EstimatedSize
SHORTCUTS = ("scApp", "scDesktop", "scUninst")
FILES = ["fExe", "fLicense", "fNotices", "fCachePlaceholder", "fUninst"]
HERE = Path(__file__).resolve().parent
SOURCE = HERE.parents[1]
PROPS = ElementTree.parse(SOURCE / "Directory.Build.props")
VERSION = PROPS.findtext(".//VersionPrefix")
FILE_VERSION = PROPS.findtext(".//FileVersion")
MSI_VERSION = VERSION


def require(condition, message):
    if not condition:
        raise ValueError(message)


def digest(path, algorithm="sha256"):
    with path.open("rb") as stream:
        return hashlib.file_digest(stream, algorithm).digest()


def main():
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("--previous-setup", type=Path, required=True)
    parser.add_argument("--app", type=Path, required=True)
    parser.add_argument("--toolchain", type=Path, required=True)
    parser.add_argument("--output", type=Path, required=True)
    parser.add_argument("--stage", type=Path, required=True)
    args = parser.parse_args()
    require(PRODUCT != PREVIOUS_PRODUCT and PRODUCT != BASE_PRODUCT,
            "A replacement release must have a distinct ProductCode.")
    args.previous_setup = args.previous_setup.resolve()
    args.app = args.app.resolve()
    args.output = args.output.resolve()
    stage = args.stage.resolve()
    tc = args.toolchain.resolve()
    require(digest(args.previous_setup).hex() == BASE_SHA256, "Unexpected base Setup hash.")
    require(not stage.exists(), "Use a new staging directory.")
    require(not args.output.exists(), "Refusing to overwrite an existing release.")
    stage.mkdir(parents=True)
    args.output.parent.mkdir(parents=True, exist_ok=True)
    env = os.environ.copy()
    env.update(DOTNET_ROOT=str(tc / "dotnetroot/usr/lib/dotnet"),
               NUGET_PACKAGES=str(tc / "nuget-packages"),
               DOTNET_CLI_TELEMETRY_OPTOUT="1", DOTNET_NOLOGO="1")
    env["LD_LIBRARY_PATH"] = str(tc / "root/usr/lib/x86_64-linux-gnu")
    dotnet = tc / "dotnetroot/usr/lib/dotnet/dotnet"
    native = tc / "root/usr/bin"
    log = (stage / "build.log").open("w")

    def run(command, cwd=None, binary=False):
        result = subprocess.run([str(part) for part in command], cwd=cwd or stage, env=env,
                                stdout=subprocess.PIPE, stderr=subprocess.PIPE, check=False)
        log.write("$ " + repr([str(part) for part in command]) + "\n")
        log.write(result.stderr.decode(errors="replace"))
        if not binary:
            log.write(result.stdout.decode(errors="replace"))
        log.flush()
        if result.returncode:
            raise RuntimeError(f"Command failed ({result.returncode}); see {log.name}.")
        return result.stdout if binary else result.stdout.decode()

    cecil = tc / "nuget-packages/mono.cecil/0.11.6/lib/netstandard2.0/Mono.Cecil.dll"
    run([dotnet, "build", HERE / "resource-tool", "-c", "Release",
         f"-p:CecilPath={cecil}", "-p:NuGetAudit=false", "--ignore-failed-sources", "-v", "minimal"])
    resource_tool = HERE / "resource-tool/bin/Release/net10.0/ResourceTool.dll"

    def resources(executable, target):
        info = json.loads(run([dotnet, resource_tool, executable, target]))
        target.with_suffix(".json").write_text(json.dumps(info, indent=2), encoding="utf-8")
        return info

    old_resources = stage / "old-resources"
    old_info = resources(args.previous_setup, old_resources)
    old_msi = old_resources / "DiscImageStudio.Setup.Payload"
    old_cab = stage / "old-app.cab"
    old_cab.write_bytes(run([native / "msiinfo", "extract", old_msi, "app.cab"], binary=True))
    old_files = stage / "old-files"
    old_files.mkdir()
    run([native / "gcab", "-x", "-C", old_files, old_cab])
    require({f.name for f in old_files.iterdir()} == set(FILES), "Unexpected CAB files.")

    def table(msi, name):
        raw = run([native / "msiinfo", "export", msi, name])
        rows = list(csv.reader(io.StringIO(raw), delimiter="\t"))
        return rows[:3], rows[3:]

    table_names = run([native / "msiinfo", "tables", old_msi]).splitlines()
    tables = {name: table(old_msi, name) for name in table_names
              if name not in {"_SummaryInformation", "_ForceCodepage"}}
    properties = dict(tables["Property"][1])
    require(properties["ProductCode"] == BASE_PRODUCT, "Unexpected base ProductCode.")
    require(properties["UpgradeCode"] == UPGRADE, "Unexpected UpgradeCode.")
    require(properties["ProductVersion"] == "10.0.1.0", "Unexpected ProductVersion.")
    require({row[0] for row in tables["Feature"][1]} == {"Main", "DesktopShortcut"},
            "Expected the final two-feature Fluent installer.")
    require({row[0] for row in tables["File"][1]} == set(FILES), "Unexpected MSI file list.")
    require(any(row[0] == UPGRADE and row[1:3] == ["10.0.1.0", "10.0.1.0"]
                and row[4] == "768" and row[6] == "SETUP_SAME_VERSION"
                for row in tables["Upgrade"][1]), "Missing same-version upgrade rule.")

    files = stage / "files"
    shutil.copytree(old_files, files)
    shutil.copyfile(args.app, files / "fExe")
    # Ship the legal notices of the exact checkout used to build the app.
    for entry, filename in [("fLicense", "LICENSE"), ("fNotices", "THIRD-PARTY-NOTICES.txt")]:
        shutil.copyfile(SOURCE / filename, files / entry)
    old_uninstall_info = resources(old_files / "fUninst", stage / "old-uninstall-resources")

    refs = tc / "net48-reference/build/.NETFramework/v4.8"
    sdk = sorted((tc / "dotnetroot/usr/lib/dotnet/sdk").iterdir())[-1]
    csc = sdk / "Roslyn/bincore/csc.dll"
    assets = SOURCE / "src/DiscImageStudio.App/Assets"
    reference_names = ["mscorlib", "System", "System.Core", "System.Xml", "System.Xaml", "WindowsBase",
                       "PresentationCore", "PresentationFramework", "UIAutomationTypes",
                       "System.Windows.Forms", "System.Drawing"]

    def compile_launcher(target, sources, embedded):
        command = [dotnet, csc, "/nologo", "/noconfig", "/nostdlib+", "/codepage:65001",
                   "/target:winexe", "/platform:x64", "/optimize+", "/deterministic+",
                   f"/win32icon:{assets / 'DiscImageStudio.ico'}", f"/out:{target}"]
        command += [f"/r:{refs / (name + '.dll')}" for name in reference_names]
        shared = [("DiscImageStudio.Installer.Styles", HERE / "InstallerStyles.xaml"),
                  ("DiscImageStudio.Setup.Icon", assets / "DiscImageStudio-256.png")]
        command += [f"/resource:{path},{name}" for name, path in embedded + shared]
        run(command + sources + [HERE / "InstallerTheme.cs"])

    def versioned_source(name):
        text = (HERE / name).read_text(encoding="utf-8")
        text = re.sub(r'(Assembly(?:File)?Version\(")[^"]+', lambda m: m[1] + FILE_VERSION, text)
        return text

    # Only the WPF wrapper is recompiled. The original scanner/deleter assembly is unchanged.
    backend = stage / "old-uninstall-resources/DiscImageStudio.Uninstall.Backend"
    uninstall_cs = stage / "Uninstall.cs"
    uninstall_cs.write_text(versioned_source("Uninstall.cs"), encoding="utf-8")
    compile_launcher(files / "fUninst", [uninstall_cs, HERE / "UninstallBackend.cs"], [
        ("DiscImageStudio.Uninstall.Layout", HERE / "Uninstall.xaml"),
        ("DiscImageStudio.Uninstall.Backend", backend),
    ])

    cabinet = stage / "app.cab"
    run([native / "gcab", "-c", "-z", "-n", cabinet, *FILES], cwd=files)
    listing = run([native / "gcab", "-t", cabinet]).splitlines()
    require(listing == FILES, "CAB order must match MSI File.Sequence.")

    msi = stage / f"DiscImageStudio-{VERSION}-win-x64.msi"
    shutil.copyfile(old_msi, msi)
    package = "{" + str(uuid.uuid4()).upper() + "}"
    run([native / "msibuild", msi, "-q",
         f"UPDATE `Property` SET `Value`='{PRODUCT}' WHERE `Property`='ProductCode'"])
    run([native / "msibuild", msi, "-q",
         f"UPDATE `Property` SET `Value`='{MSI_VERSION}' WHERE `Property`='ProductVersion'"])
    # CostFinalize sees the installed, versioned app before RemoveExistingProducts.
    # Leaving the new EXE unversioned can skip its copy, then remove the old EXE.
    versioned_files = {"fExe", "fUninst"}
    for entry in ["fExe", "fLicense", "fNotices", "fUninst"]:
        version = f",`Version`='{FILE_VERSION}'" if entry in versioned_files else ""
        run([native / "msibuild", msi, "-q",
             f"UPDATE `File` SET `FileSize`={(files / entry).stat().st_size}{version} WHERE `File`='{entry}'"])

    # Settings > Apps shows the visible custom uninstall entry (the MSI's own entry is hidden
    # by ARPSYSTEMCOMPONENT), whose DisplayVersion and EstimatedSize were fixed at 10.0.1.
    installed_kb = sum((files / entry).stat().st_size for entry in FILES) // 1024
    arp_rows = {ARP_VERSION_ROW: MSI_VERSION, ARP_SIZE_ROW: f"#{installed_kb}"}
    for key, value in arp_rows.items():
        run([native / "msibuild", msi, "-q",
             f"UPDATE `Registry` SET `Value`='{value}' WHERE `Registry`='{key}'"])

    # The shortcuts carried no icon of their own, so Explorer read it from the 200 MB
    # single-file exe; after an upgrade replaced that exe it could show a blank, cached
    # icon. They now use the MSI's AppIcon.ico (the app icon), which Windows copies to
    # %WINDIR%\Installer\{ProductCode}\, a new path for every release.
    for key in SHORTCUTS:
        run([native / "msibuild", msi, "-q",
             f"UPDATE `Shortcut` SET `Icon_`='AppIcon.ico', `IconIndex`=0 WHERE `Shortcut`='{key}'"])

    # Each release replaces every earlier one of the family: 11.x, 10.0.1.x and the
    # retired 10.0.2–10.0.4.1 preview series are all below it and are upgraded in place.
    # Windows Settings > Apps shows the MSI ProductVersion, the plain VersionPrefix.
    upgrades = [
        [UPGRADE, "", MSI_VERSION, "", "1", "", "WIX_UPGRADE_DETECTED"],
        [UPGRADE, MSI_VERSION, MSI_VERSION, "", "768", "", "SETUP_SAME_VERSION"],
        [UPGRADE, MSI_VERSION, "", "", "2", "", "WIX_DOWNGRADE_DETECTED"],
    ]

    def replace_table(name, rows):
        path = stage / (name + ".idt")
        with path.open("w", newline="") as output:
            csv.writer(output, delimiter="\t", lineterminator="\r\n").writerows(tables[name][0] + rows)
        run([native / "msibuild", msi, "-q", f"DROP TABLE `{name}`", "-i", path])

    replace_table("Upgrade", upgrades)

    # The launcher lets people choose the install folder, so the package must find that
    # folder again when it is repaired or removed. The folder is already written to
    # HKLM\Software\DiscImageStudio\InstallDir (64-bit view); AppSearch reads it into
    # SAVEDINSTALLDIR and, only for the installed product, copies it to INSTALLDIR.
    # New installs and upgrades keep the INSTALLDIR the launcher passes.
    remembered = {
        "AppSearch": [["SAVEDINSTALLDIR", "sigSavedInstallDir"]],
        "RegLocator": [["sigSavedInstallDir", "2", "Software\\DiscImageStudio", "InstallDir", "16"]],
        "CustomAction": [["SetInstallDirFromSaved", "51", "INSTALLDIR", "[SAVEDINSTALLDIR]", ""]],
        "InstallExecuteSequence": [["AppSearch", "", "50"],
                                   ["SetInstallDirFromSaved", "Installed AND SAVEDINSTALLDIR", "60"]],
        "InstallUISequence": [["AppSearch", "", "50"],
                              ["SetInstallDirFromSaved", "Installed AND SAVEDINSTALLDIR", "60"]],
    }
    for name, rows in remembered.items():
        require(not any(row[0] in {r[0] for r in rows} for row in tables[name][1]), f"{name} already has these rows.")
        replace_table(name, tables[name][1] + rows)

    launch_conditions = tables["LaunchCondition"][1]
    secure = ";".join([row[6] for row in upgrades] + ["SAVEDINSTALLDIR"])
    run([native / "msibuild", msi, "-q",
         f"UPDATE `Property` SET `Value`='{secure}' WHERE `Property`='SecureCustomProperties'"])
    # The previous wrapper updated fUninst without refreshing its old MSI hash.
    # Recompute every entry from the exact bytes being embedded, including that row.
    for filename in FILES:
        parts = struct.unpack("<4i", digest(files / filename, "md5"))
        assignments = ",".join(f"`HashPart{i}`={value}" for i, value in enumerate(parts, 1))
        run([native / "msibuild", msi, "-q",
             f"UPDATE `MsiFileHash` SET {assignments} WHERE `File_`='{filename}'"])
    run([native / "msibuild", msi, "-a", "app.cab", cabinet])
    run([native / "msibuild", msi, "-s", f"Disc Image Studio {VERSION} (x64)",
         "Disc Image Studio", "x64;2052", package])
    run([sys.executable, HERE / "edit-summary.py", msi, f"Disc Image Studio {VERSION} Windows x64 installer"])

    # Compile the existing WPF launcher; only release identity and previous product change.
    setup_source = versioned_source("Setup.cs")
    setup_source = re.sub(r'(internal const string ProductCode = ")[^"]+', lambda m: m[1] + PRODUCT, setup_source)
    setup_source = re.sub(r'(internal const string PreviousProductCode = ")[^"]+', lambda m: m[1] + PREVIOUS_PRODUCT, setup_source)
    setup_source = setup_source.replace("DiscImageStudio-10.0.1-win-x64.msi", f"DiscImageStudio-{VERSION}-win-x64.msi")
    setup_cs = stage / "Setup.cs"
    setup_cs.write_text(setup_source, encoding="utf-8")
    compile_launcher(args.output, [setup_cs], [
        ("DiscImageStudio.Setup.Payload", msi),
        ("DiscImageStudio.Setup.Layout", HERE / "Setup.xaml"),
    ])

    # Verify the *delivered EXE*, not just staging inputs.
    final_resources = stage / "verify-resources"
    final_info = resources(args.output, final_resources)
    embedded_msi = final_resources / "DiscImageStudio.Setup.Payload"
    require(digest(embedded_msi) == digest(msi), "Setup payload mismatch.")
    require(final_info["architecture"] == "AMD64", "Setup must be x64.")
    require(final_info["runtime"] == "v4.0.30319", "Unexpected launcher runtime.")
    constants = {entry["field"].split("::")[-1]: entry["value"] for entry in final_info["constants"]}
    require(constants["ProductCode"] == PRODUCT and constants["PreviousProductCode"] == PREVIOUS_PRODUCT,
            "Launcher and MSI identities disagree.")
    for name, path in [("DiscImageStudio.Setup.Layout", HERE / "Setup.xaml"),
                       ("DiscImageStudio.Installer.Styles", HERE / "InstallerStyles.xaml"),
                       ("DiscImageStudio.Setup.Icon", assets / "DiscImageStudio-256.png")]:
        require(digest(path) == digest(final_resources / name), "Installer UI resource mismatch.")
    final_table_names = run([native / "msiinfo", "tables", embedded_msi]).splitlines()
    require(set(table_names) == set(final_table_names), "MSI table set changed.")
    require(run([native / "msiinfo", "export", old_msi, "_ForceCodepage"])
            == run([native / "msiinfo", "export", embedded_msi, "_ForceCodepage"]),
            "MSI string codepage changed.")
    allowed = {"Property": {"ProductCode", "ProductVersion", "SecureCustomProperties"},
               "File": {"fExe", "fUninst", "fLicense", "fNotices"}, "MsiFileHash": {"fExe", "fUninst", "fLicense", "fNotices"},
               "Upgrade": {UPGRADE},
               "Registry": {ARP_VERSION_ROW, ARP_SIZE_ROW},
               "Shortcut": set(SHORTCUTS),
               "LaunchCondition": {"NOT WIX_DOWNGRADE_DETECTED", "NOT WIX_DOWNGRADE_DETECTED AND NOT SETUP_NEWER_LEGACY"}}
    changes = {}
    for name, (headers, rows) in tables.items():
        after_headers, after_rows = table(embedded_msi, name)
        require(headers == after_headers, f"MSI schema changed: {name}")
        # Several MSI tables have composite keys; compare complete sorted row sets.
        before_set = {tuple(row) for row in rows}
        after_set = {tuple(row) for row in after_rows}
        removed, added = before_set - after_set, after_set - before_set
        if name in remembered:
            require(not removed and added == {tuple(row) for row in remembered[name]},
                    f"Wrong install-folder rows: {name}")
            changes[name] = {"before": [], "after": sorted(added)}
            continue
        require(name == "Upgrade" or len(removed) == len(added), f"MSI row count changed: {name}")
        if removed or added:
            require(name in allowed and all(row[0] in allowed[name] for row in removed | added),
                    f"Unexpected MSI change: {name}")
            changes[name] = {"before": sorted(removed), "after": sorted(added)}
    require(dict(table(embedded_msi, "Property")[1])["ProductCode"] == PRODUCT,
            "Wrong final MSI ProductCode.")
    final_properties = dict(table(embedded_msi, "Property")[1])
    require(final_properties["ProductVersion"] == MSI_VERSION, "Wrong MSI ProductVersion.")
    require(final_properties["SecureCustomProperties"] == secure, "Wrong secure upgrade properties.")
    require(sorted(table(embedded_msi, "Upgrade")[1]) == sorted(upgrades), "Wrong upgrade ranges.")
    final_shortcuts = {row[0]: (row[8], row[9]) for row in table(embedded_msi, "Shortcut")[1]}
    require(all(final_shortcuts[key] == ("AppIcon.ico", "0") for key in SHORTCUTS), "Shortcuts lack the app icon.")
    final_registry = {row[0]: row[4] for row in table(embedded_msi, "Registry")[1]}
    require(all(final_registry[key] == value for key, value in arp_rows.items()),
            "Wrong DisplayVersion or EstimatedSize in the Settings > Apps entry.")
    require(table(embedded_msi, "LaunchCondition")[1] == launch_conditions, "Wrong downgrade protection.")
    summary_before = run([native / "msiinfo", "suminfo", old_msi])
    summary_after = run([native / "msiinfo", "suminfo", embedded_msi])
    old_lines = summary_before.splitlines()
    new_lines = summary_after.splitlines()
    require(len(old_lines) == len(new_lines), "MSI summary shape changed.")
    for old, new in zip(old_lines, new_lines):
        if old.startswith("Revision number (UUID):"):
            require(new == "Revision number (UUID): " + package, "Wrong MSI PackageCode.")
        elif old.startswith("Subject:"):
            require(new == f"Subject: Disc Image Studio {VERSION} (x64)", "Wrong MSI summary version.")
        elif old.startswith("Comments:"):
            require(new == f"Comments: Disc Image Studio {VERSION} Windows x64 installer", "Wrong MSI comments version.")
        else:
            require(old == new, f"Unexpected summary change: {old!r} -> {new!r}")

    streams = run([native / "msiinfo", "streams", old_msi]).splitlines()
    require(set(streams) == set(run([native / "msiinfo", "streams", embedded_msi]).splitlines()),
            "MSI stream list changed.")
    for name in streams:
        if name != "app.cab" and not name.startswith("\x05"):
            require(run([native / "msiinfo", "extract", old_msi, name], binary=True)
                    == run([native / "msiinfo", "extract", embedded_msi, name], binary=True),
                    f"MSI resource changed: {name}")
    verify_cab = stage / "verify-app.cab"
    verify_cab.write_bytes(run([native / "msiinfo", "extract", embedded_msi, "app.cab"], binary=True))
    require(digest(verify_cab) == digest(cabinet), "Embedded CAB mismatch.")
    verify_files = stage / "verify-files"
    verify_files.mkdir()
    run([native / "gcab", "-x", "-C", verify_files, verify_cab])
    require({f.name for f in verify_files.iterdir()} == set(FILES), "Final CAB file list changed.")
    for filename in FILES:
        require(digest(verify_files / filename) == digest(files / filename), f"Bad final {filename}.")
        if filename == "fCachePlaceholder":
            require(digest(verify_files / filename) == digest(old_files / filename),
                    f"Preserved file changed: {filename}")
    file_versions = {row[0]: row[4] for row in table(embedded_msi, "File")[1]}
    for entry in versioned_files:
        require(file_versions.get(entry) == FILE_VERSION, f"Wrong MSI File.Version for {entry}.")
    for row in table(embedded_msi, "File")[1]:
        require(int(row[3]) == (verify_files / row[0]).stat().st_size, f"Wrong FileSize: {row[0]}")
    for row in table(embedded_msi, "MsiFileHash")[1]:
        require(tuple(map(int, row[2:])) == struct.unpack("<4i", digest(verify_files / row[0], "md5")),
                f"Wrong MSI file hash: {row[0]}")
    final_uninstall_info = resources(verify_files / "fUninst", stage / "verify-uninstall-resources")
    require(digest(stage / "verify-uninstall-resources/DiscImageStudio.Uninstall.Backend") == digest(backend),
            "Original data removal backend changed.")
    for name, path in [("DiscImageStudio.Uninstall.Layout", HERE / "Uninstall.xaml"),
                       ("DiscImageStudio.Installer.Styles", HERE / "InstallerStyles.xaml")]:
        require(digest(path) == digest(stage / "verify-uninstall-resources" / name), "Uninstaller UI resource mismatch.")
    app_pe = json.loads(run([sys.executable, HERE / "verify-setup-pe.py", verify_files / "fExe", FILE_VERSION, "--app"]))
    native_pe = json.loads(run([sys.executable, HERE / "verify-setup-pe.py", args.output, FILE_VERSION]))
    uninstaller_pe = json.loads(run([sys.executable, HERE / "verify-setup-pe.py", verify_files / "fUninst", FILE_VERSION]))
    (stage / "native-version.json").write_text(json.dumps(native_pe, indent=2) + "\n")
    result = {
        "setup": {"path": str(args.output), "bytes": args.output.stat().st_size,
                  "sha256": digest(args.output).hex().upper(), "fileVersion": FILE_VERSION},
        "application": {"bytes": args.app.stat().st_size,
                        "sha256": digest(args.app).hex().upper()},
        "previousSetupSha256": BASE_SHA256.upper(), "productCode": PRODUCT,
        "previousProductCode": PREVIOUS_PRODUCT, "packageCode": package, "upgradeCode": UPGRADE,
        "uninstallerSha256": digest(verify_files / "fUninst").hex().upper(),
        "uninstallerBackendSha256": digest(backend).hex().upper(),
        "uninstallerBackendPreservedByteForByte": True, "installerAndUninstallerUi": "Windows 10",
        "allMsiFileSizesAndHashesVerified": True, "msiTableChanges": changes,
        "sameVersionAndPreviewMigrationRulesVerified": True, "otherMsiTablesAndResourcesPreserved": True,
        "authenticode": "unsigned",
        "nativePeVerification": native_pe, "applicationNativePeVerification": app_pe,
        "uninstallerNativePeVerification": uninstaller_pe,
    }
    info_path = args.output.parent / "BUILD-INFO.json"
    info_path.write_text(json.dumps(result, indent=2) + "\n", encoding="utf-8")
    args.output.with_suffix(".exe.sha256").write_text(
        digest(args.output).hex() + "  " + args.output.name + "\n", encoding="utf-8")
    log.close()
    print(json.dumps(result, indent=2))


if __name__ == "__main__":
    main()
