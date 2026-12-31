"""Simulated adb responses only. No headset or Android SDK needed."""

import contextlib
import io
import subprocess
import unittest
from unittest.mock import patch

import preflight

SERIAL = "TEST-QUEST-SERIAL"
QUEST = f"{SERIAL}    device usb:1-2 product:eureka model:Quest_3 device:eureka transport_id:9\n"
OTHER = "TEST-PUCK    device model:XREAL device:puck\n"
APP = "package:com.mrhegemon.xrmusicviz versionCode:7"
PHONE = "package:com.mrhegemon.xrmusicviz.phone versionCode:7"


class PreflightTests(unittest.TestCase):
    def simulate(self, devices, responses, *args, expected=1):
        output = io.StringIO()
        listing = "List of devices attached\n" + devices
        replies = [subprocess.CompletedProcess([], 0, r, "") if isinstance(r, str) else r
                   for r in [listing, *responses]]
        with patch.object(subprocess, "run", side_effect=replies) as run, \
                contextlib.redirect_stdout(output), contextlib.redirect_stderr(output):
            self.assertEqual(preflight.main(list(args)), expected, output.getvalue())
        self.assertNotIn(SERIAL, output.getvalue())
        commands = [call.args[0] for call in run.call_args_list]
        self.assertEqual(commands[0][1:], ["devices", "-l"])
        self.assertEqual(len(commands), len(replies))
        for command in commands[1:]:
            self.assertEqual(command[1:4], ["-s", SERIAL, "shell"])
        return output.getvalue(), commands

    def test_explicit_selection_and_only_targeted_read_commands(self):
        text, commands = self.simulate(
            OTHER + QUEST, ["Quest 3", PHONE + "\n" + APP, "14", "TEST.1", "90", "12345"],
            "--serial", SERIAL, "--adb", "/sdk tools/adb", expected=0)
        self.assertTrue(all(cmd[0] == "/sdk tools/adb" for cmd in commands))
        self.assertEqual([cmd[4:] for cmd in commands[1:]], [
            ["getprop", "ro.product.model"],
            ["pm", "list", "packages", "-e", "--show-versioncode", "--user", "current", preflight.PACKAGE],
            ["getprop", "ro.build.version.release"],
            ["getprop", "ro.build.id"],
            ["cmd", "battery", "get", "level"],
            ["pidof", preflight.PACKAGE],
        ])
        self.assertIn("build 7", text)
        self.assertIn("Android 14", text)
        self.assertIn("Battery 90%", text)
        self.assertIn("process detected", text)
        self.assertNotIn("12345", text)
        self.assertNotIn("TEST-PUCK", text)

    def test_refuse_before_shell(self):
        for devices, args, message in [
            ("", [], "not found"), (OTHER, [], "Cannot confirm"),
            (QUEST + OTHER, [], "Multiple devices"),
            (QUEST + OTHER, ["--serial", "TEST-PUCK"], "Cannot confirm"),
            (QUEST, ["--serial", "absent"], "not found"),
            (QUEST.replace("Quest_3", "Quest_3S"), [], "Cannot confirm"),
            (QUEST.replace("device:eureka", "device:puck"), [], "Cannot confirm"),
            (SERIAL + " unauthorized", [], "debugging prompt"),
            (SERIAL + " offline", [], "unavailable"),
        ]:
            with self.subTest(devices=devices, args=args):
                self.assertIn(message, self.simulate(devices, [], *args)[0])

    def test_changed_device_cannot_reach_package_query(self):
        self.assertIn("model verification failed", self.simulate(QUEST, ["Quest 2"])[0])

    def test_exact_package_and_build_required(self):
        for packages in ["", PHONE, APP.replace(":7", ":70"), APP.replace(":7", ":5"), APP.split()[0]]:
            with self.subTest(packages=packages):
                self.simulate(QUEST, ["Quest 3", packages])

    def test_future_build_and_stopped_process(self):
        text, _ = self.simulate(QUEST, ["Meta Quest 3", APP.replace(":7", ":8"), "", "", "",
                                       subprocess.CompletedProcess([], 1, "", "")],
                                "--expected-code", "8", expected=0)
        self.assertIn("build 8", text)
        self.assertIn("Unknown Sources", text)

    def test_unsupported_optional_queries_do_not_block_or_leak(self):
        failed = subprocess.CompletedProcess([], 1, "", SERIAL)
        text, _ = self.simulate(QUEST, ["Quest 3", APP, failed, failed, failed, failed], expected=0)
        self.assertNotIn("Battery", text)
        self.assertNotIn("Unknown Sources", text)

    def test_adb_errors_are_actionable_and_redacted(self):
        for failure, message in [(FileNotFoundError(), "--adb"),
                                 (subprocess.TimeoutExpired(SERIAL, 8), "timed out"),
                                 (subprocess.CompletedProcess([], 1, "", SERIAL), "query failed")]:
            with self.subTest(message=message):
                self.assertIn(message, self.simulate(QUEST, [failure])[0])
