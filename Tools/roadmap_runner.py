"""Junkyard Garage local roadmap. Run with Python 3.10+ and the signed-in Codex CLI."""
import html
import json
import os
import re
import secrets
import shutil
import subprocess
import threading
import time
import webbrowser
from http.server import BaseHTTPRequestHandler, ThreadingHTTPServer
from pathlib import Path

ROOT = Path(__file__).resolve().parents[1]
PAGE = ROOT / "Roadmap.html"
ADDRESS = ("127.0.0.1", 49376)
HOST = "%s:%s" % ADDRESS
ORIGIN = "http://" + HOST
TOKEN = secrets.token_urlsafe(32)
LOCK = threading.Lock()
state = {"status": "Ready", "name": "", "result": ""}
last_visit = time.monotonic()


def tasks(page):
    """Only the project file defines requests. Browser input is a task identifier."""
    result = {}
    pattern = r'<details[^>]*><summary><b>(\d+)</b>([^<]+)<em>[^<]*</em></summary>(.*?)</details>'
    for number, phase, body in re.findall(pattern, page, re.S):
        items = re.findall(r'<li><span>([^<]+)</span><strong>([^<]+)</strong>', body)
        label = "Phase " + number + " / " + html.unescape(phase)
        if items:
            for i, (name, status) in enumerate(items):
                action = ("Playtest this feature and fix any reproduced problems" if status=="Playtest"
                          else "Implement the missing functionality for this feature")
                result[f"next-{number}-{i}"] = (label, html.unescape(name), action, "ROADMAP-2.md")
        else:
            result["original-"+number] = (label, html.unescape(phase),
                "Pick and implement one unfinished feature in this original phase", "ROADMAP.md")
    return result


def request_for(task):
    label, name, action, doc = task
    return (f"Junkyard Garage Unity project, {doc}, {label}. {action}: {name}.\n"
            "Work only on this item. Check existing progress first. Preserve saves and unrelated changes. "
            "Run isolated Unity tests and fix regressions. Update the local roadmap and Roadmap.html. "
            "Rebuild the Windows preview after game changes. Commit only related files and push to the existing "
            "GitHub remote after passing tests. Never force push. Leave access settings and credentials alone. "
            "Report results, commit, and any blockers. Do not launch additional roadmap tasks.")


def cli():
    found = shutil.which("codex.exe") or shutil.which("codex")
    if found:
        return found
    folder = Path(os.getenv("LOCALAPPDATA", "")) / "OpenAI/Codex/bin"
    candidates = list(folder.glob("*/codex.exe"))
    if not candidates:
        raise FileNotFoundError("Install and sign in to Codex first.")
    return str(max(candidates, key=lambda p: p.stat().st_mtime))


def run(prompt):
    try:
        completed = subprocess.run(
            [cli(), "exec", "--sandbox", "workspace-write", "--color", "never", "-"],
            cwd=ROOT, input=prompt, encoding="utf-8", errors="replace",
            stdout=subprocess.PIPE, stderr=subprocess.DEVNULL,
            creationflags=getattr(subprocess, "CREATE_NO_WINDOW", 0))
        outcome = "Review result" if completed.returncode == 0 else "Stopped"
        message = completed.stdout.strip() or "Check Codex sign-in and project access, then try again."
    except OSError as exc:
        outcome, message = "Stopped", str(exc)
    with LOCK:
        state.update(status=outcome, result=message)


class Handler(BaseHTTPRequestHandler):
    def log_message(self, *args):
        pass

    def send(self, code, value, markup=False):
        data = (value if markup else json.dumps(value)).encode()
        self.send_response(code)
        self.send_header("Content-Type", ("text/html" if markup else "application/json")+"; charset=utf-8")
        self.send_header("Cache-Control", "no-store")
        self.send_header("Content-Security-Policy", "default-src 'self'; script-src 'unsafe-inline'; style-src 'unsafe-inline'; frame-ancestors 'none'; base-uri 'none'; form-action 'none'")
        self.send_header("Referrer-Policy", "no-referrer")
        self.send_header("Content-Length", str(len(data)))
        self.end_headers()
        self.wfile.write(data)

    def do_GET(self):
        global last_visit
        if self.headers.get("Host") != HOST:
            return self.send(403, {})
        if self.path == "/":
            last_visit = time.monotonic()
            page = PAGE.read_text(encoding="utf8")
            return self.send(200, page.replace("/*LOCAL_RUNNER*/null", json.dumps(TOKEN)), True)
        return self.send(404, {})

    def do_POST(self):
        global last_visit
        if (self.headers.get("Host") != HOST or self.headers.get("Origin") != ORIGIN or
                self.headers.get("X-Roadmap") != TOKEN):
            return self.send(403, {})
        last_visit = time.monotonic()
        if self.path == "/status":
            with LOCK:
                snapshot = state.copy()
            return self.send(200, snapshot)
        if self.path not in ("/preview", "/start"):
            return self.send(404, {})
        length = self.headers.get("Content-Length", "")
        if not length.isdigit() or not 0 < int(length) <= 512:
            return self.send(400, {})
        try:
            key, name = json.loads(self.rfile.read(int(length)))
            task = tasks(PAGE.read_text(encoding="utf8"))[key]
            if task[1] != name:
                raise ValueError()
        except (ValueError, TypeError, KeyError):
            return self.send(400, {"error":"Task unavailable. Reload the roadmap."})
        prompt = request_for(task)
        if self.path == "/preview":
            return self.send(200, {"prompt":prompt})
        with LOCK:
            if state["status"] == "Running":
                return self.send(409, {"error":"A task is already running. Check its result first."})
            state.update(status="Running", name=name, result="")
            threading.Thread(target=run, args=(prompt,), daemon=False).start()
        self.send(202, {"started":True})


def main():
    try:
        server = ThreadingHTTPServer(ADDRESS, Handler)
    except OSError as exc:
        if exc.errno not in (98, 10048):
            raise
        webbrowser.open(ORIGIN+"/#next")
        return
    with server:
        server.timeout = 2
        webbrowser.open(ORIGIN+"/#next")
        while time.monotonic()-last_visit < 3600 or state["status"] == "Running":
            server.handle_request()


if __name__ == "__main__":
    main()
