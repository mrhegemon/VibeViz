"""Read-only ADB checks before a Vibe Vision headset test."""

import argparse
import re
import subprocess
import sys

PACKAGE = "com.mrhegemon.xrmusicviz"
BUILD = 7


class CheckFailed(Exception):
    pass


def quest_model(value):
    return value.lower().replace(" ", "_") in ("quest_3", "meta_quest_3", "oculus_quest_3")


def select_device(listing, serial):
    rows = [line.split() for line in listing.splitlines()
            if line.strip() and not line.startswith(("List of devices", "*"))]
    if serial is not None:
        rows = [row for row in rows if row[0] == serial]
    if not rows:
        raise CheckFailed("Quest not found. Connect it, wake it and check adb devices -l.")
    if len(rows) != 1:
        raise CheckFailed("Multiple devices. Use adb devices -l and pass --serial for your Quest 3.")
    row = rows[0]
    if row[1:2] == ["unauthorized"]:
        raise CheckFailed("Unlock the headset and accept its USB debugging prompt.")
    if row[1:2] != ["device"]:
        raise CheckFailed("Device unavailable. Check the connection and Developer Mode, then retry.")

    # Reject other devices before any shell command, even with an explicit --serial.
    fields = dict(item.split(":", 1) for item in row[2:] if ":" in item)
    if not quest_model(fields.get("model", "")) or fields.get("device", "eureka") != "eureka":
        raise CheckFailed("Cannot confirm Quest 3 from adb devices -l. Check the model and --serial.")
    return row[0]


def check(args):
    def adb(*command, optional=False):
        try:
            result = subprocess.run([args.adb, *command], capture_output=True, text=True,
                                    errors="replace", timeout=8, stdin=subprocess.DEVNULL)
        except OSError:
            raise CheckFailed("Cannot start adb. Install Android platform tools or pass --adb PATH.")
        except subprocess.TimeoutExpired:
            if optional:
                return ""
            raise CheckFailed("ADB timed out. Wake the headset and check the USB connection.")
        if result.returncode:
            if optional:
                if "pidof" in command and result.returncode == 1 and not result.stderr.strip():
                    return "stopped"
                return ""
            raise CheckFailed("ADB query failed. Check adb devices -l and confirm debugging access.")
        return result.stdout.strip()

    serial = select_device(adb("devices", "-l"), args.serial)
    target = ("-s", serial, "shell")
    if not quest_model(adb(*target, "getprop", "ro.product.model")):
        raise CheckFailed("Quest 3 model verification failed. Check the selected headset.")

    # Android treats the last argument as a substring filter. Require an exact package match.
    packages = adb(*target, "pm", "list", "packages", "-e", "--show-versioncode",
                   "--user", "current", PACKAGE)
    match = re.search(r"^package:" + re.escape(PACKAGE) + r"[ \t]+versionCode:(\d+)\s*$", packages, re.M)
    if not match:
        raise CheckFailed("Cannot verify the enabled Quest app for this user. Check the APK and installation.")
    code = int(match[1])
    if code != args.expected_code:
        raise CheckFailed(f"Installed build {code}, expected {args.expected_code}. Check the release or --expected-code.")

    print(f"Quest 3 verified · {PACKAGE} · build {code}")
    for label, prop in (("Android", "ro.build.version.release"), ("OS build", "ro.build.id")):
        value = adb(*target, "getprop", prop, optional=True)
        if re.fullmatch(r"[A-Za-z0-9._-]{1,64}", value):
            print(label, value)
    level = adb(*target, "cmd", "battery", "get", "level", optional=True)
    if re.fullmatch(r"[0-9]{1,3}", level) and int(level) <= 100:
        print(f"Battery {level}%")
    process = adb(*target, "pidof", PACKAGE, optional=True)
    if process == "stopped":
        print("Open Vibe Vision from Unknown Sources when ready.")
    elif re.fullmatch(r"\d+(?: +\d+)*", process):
        print("Vibe Vision process detected.")


def main(argv=None):
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("--serial", help="Quest 3 serial from adb devices -l when multiple devices are listed")
    parser.add_argument("--adb", default="adb", help="path to the adb executable")
    parser.add_argument("--expected-code", type=int, default=BUILD, help="required APK version code (default %(default)s)")
    args = parser.parse_args(argv)
    if args.expected_code < 1:
        parser.error("--expected-code must be positive")
    try:
        check(args)
    except CheckFailed as error:
        print(error, file=sys.stderr)
        return 1
    return 0


if __name__ == "__main__":
    sys.exit(main())
