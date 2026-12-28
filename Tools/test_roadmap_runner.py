"""Run from the project root with python -B Tools/test_roadmap_runner.py."""
import json
from http.client import HTTPConnection
import threading
import unittest
from unittest.mock import patch
import roadmap_runner as app


class LauncherChecks(unittest.TestCase):
    def test_full_phase(self):
        catalog = app.tasks(app.PAGE.read_text(encoding="utf8"))
        self.assertEqual(sum(k.startswith("full-") for k in catalog), 17)
        prompt = app.request_for(catalog["full-next-01"])
        for i in range(8):
            self.assertIn(catalog[f"next-01-{i}"][1], prompt)
        self.assertNotIn(catalog["next-02-0"][1], prompt)
        self.assertIn("Playtest goal", app.request_for(catalog["full-original-01"]))
        self.assertIn("Work only on this item", app.request_for(catalog["next-01-0"]))

    @patch.object(app,"save_report")
    def test_progress(self, save_report):
        import io
        import subprocess
        from unittest.mock import MagicMock
        worker = MagicMock()
        worker.__enter__.return_value = worker
        worker.wait.return_value = 0
        events = [
            {"type":"thread.started"},
            {"type":"item.completed","item":{"type":"agent_message","phase":"commentary","text":"Checking paint"}},
            {"type":"item.started","item":{"type":"command_execution","command":"private"}},
            {"type":"item.completed","item":{"type":"agent_message","phase":"final_answer","text":"Verified"}}
        ]
        worker.stdout = io.StringIO("\n".join(map(json.dumps, events)))
        with patch.dict(app.state, status="Running", checks=0), patch.object(app, "cli",return_value="mock"), patch.object(subprocess,"Popen",return_value=worker), patch.object(app,"progress",wraps=app.progress) as activity:
            app.run("Test only")
            activity.assert_called_with("Checking paint")
            self.assertEqual(app.state["result"],"Verified")
            self.assertEqual(app.state["checks"],1)
            self.assertNotIn("private",str(app.state))
            worker.stdout = io.StringIO("access denied")
            worker.wait.return_value = 1
            app.run("Test only")
            self.assertEqual(app.state["status"],"Stopped")
            self.assertIn("Permission",app.state["result"])

    def test_dispatch(self):
        catalog = app.tasks(app.PAGE.read_text(encoding="utf8"))
        self.assertGreaterEqual(len(catalog), 98)
        key = "next-01-0"
        name = catalog[key][1]
        self.assertIn("Playtest", app.request_for(catalog[key]))
        with app.ThreadingHTTPServer(("127.0.0.1", 0), app.Handler) as server:
            def post(path, item, token=app.TOKEN, origin=app.ORIGIN):
                http = HTTPConnection(*server.server_address, timeout=5)
                try:
                    http.request("POST", path, json.dumps(item), {
                        "Host":app.HOST,"Origin":origin,"X-Roadmap":token})
                    result = http.getresponse()
                    result.read()
                    return result.status
                finally:
                    http.close()

            threading.Thread(target=server.serve_forever, daemon=True).start()
            started = threading.Event()
            calls = []
            def simulate(prompt):
                calls.append(prompt)
                started.set()
            try:
                with patch.object(app, "run", simulate):
                    choice = [key, name]
                    self.assertEqual(post("/start", choice, token="bad"), 403)
                    self.assertEqual(post("/start", choice, origin="https://example.org"), 403)
                    self.assertEqual(post("/start", ["unknown", name]), 400)
                    self.assertEqual(post("/start", [key, "different item"]), 400)
                    self.assertEqual(post("/preview", choice), 200)
                    self.assertFalse(calls)
                    self.assertEqual(post("/start", choice), 202)
                    self.assertTrue(started.wait(2))
                    self.assertEqual(post("/start", choice), 409)
                    self.assertEqual(calls, [app.request_for(catalog[key])])
            finally:
                server.shutdown()


if __name__ == "__main__":
    unittest.main()
