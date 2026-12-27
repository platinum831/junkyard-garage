"""Run from the project root with python -B Tools/test_roadmap_runner.py."""
import json
from http.client import HTTPConnection
import threading
import unittest
from unittest.mock import patch
import roadmap_runner as app


class LauncherChecks(unittest.TestCase):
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
