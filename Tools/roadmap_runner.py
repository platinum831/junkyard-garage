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
        section = "next" if items else "original"
        doc = "ROADMAP-2.md" if items else "ROADMAP.md"
        goals = [html.unescape(re.sub("<[^>]+>", "", p)) for p in re.findall(r"<p>(.*?)</p>", body, re.S)]
        lines = [f"{i}. [{status}] {html.unescape(name)}" for i, (name, status) in enumerate(items, 1)]
        result[f"full-{section}-{number}"] = (label, "Full phase " + label[6:],
            "\n".join(lines + goals), doc)
    return result


def request_for(task):
    label, name, action, doc = task
    if name.startswith("Full phase "):
        return (f"Junkyard Garage Unity project, {doc}, {label}. Complete this entire phase only.\n{action}\n\n"
                "Check current progress against the phase in the document. Work in order. Playtest and fix existing "
                "features, expand partial ones and implement missing ones. Report the current item number and title "
                "in progress messages. Preserve saves and unrelated changes. For each item run isolated Unity tests, "
                "fix regressions, rebuild Windows after game changes, update the roadmap document and Roadmap.html "
                "and commit and push only related tested changes separately. Never force push or change access settings "
                "or credentials. Continue independent items after blockers. Before finishing reconcile both roadmaps "
                "with verified results. Report tests, commits and unfinished work. Do not launch additional roadmap tasks.")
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


def report_path():
    return ROOT / "Logs" / "roadmap-result.json"


def save_report():
    # Only keep the latest visible report. Never store the launcher token or command output.
    try:
        dest = report_path()
        dest.parent.mkdir(exist_ok=True)
        temp = dest.with_suffix(".tmp")
        temp.write_text(json.dumps({key:state.get(key) for key in ("status","key","name","result")}), encoding="utf8")
        temp.replace(dest)
    except OSError:
        pass


def restore_report():
    try:
        recent = json.loads(report_path().read_text(encoding="utf8"))
        if isinstance(recent,dict) and recent.get("status") in ("Stopped","Review result"):
            state.update({k:recent[k] for k in ("status","key","name","result") if isinstance(recent.get(k),str)})
    except (OSError,ValueError):
        pass


def progress(text):
    with LOCK:
        state.update(progress=text[:900], updated=time.time())


def failure_hint(text):
    low = text.lower()
    if any(s in low for s in ("rate limit", "usage limit", "quota")):
        return "Codex usage limit reached. Check your account before retrying."
    if any(s in low for s in ("login", "sign in", "unauthorized", "authentication")):
        return "Open Codex and check the signed-in account."
    if "trust" in low:
        return "Open this project in Codex and review its trust settings."
    if "network" in low or "connection" in low:
        return "Codex lost its connection. Check the network before retrying."
    if "permission" in low or "access denied" in low:
        return "Permission is needed. Open this project in Codex to review access."
    return ""


def run(prompt):
    outcome, message = "Stopped", ""
    answer = hint = ""
    try:
        # Read only user-facing messages. Never forward shell output or internal events.
        with subprocess.Popen(
            [cli(), "exec", "--sandbox", "workspace-write", "--json", "--color", "never", "-"],
            cwd=ROOT, stdin=subprocess.PIPE, stdout=subprocess.PIPE, stderr=subprocess.STDOUT,
            encoding="utf-8", errors="replace", creationflags=getattr(subprocess, "CREATE_NO_WINDOW", 0)
        ) as worker:
            worker.stdin.write(prompt+"\n")
            worker.stdin.close()
            for line in worker.stdout:
                try:
                    event = json.loads(line)
                except ValueError:
                    hint = failure_hint(line) or hint
                    continue
                if not isinstance(event, dict):
                    continue
                kind = event.get("type")
                item = event.get("item") or {}
                if kind == "thread.started":
                    progress("Connected to Codex. Reading the project…")
                elif kind == "item.completed" and item.get("type") == "agent_message":
                    text = item.get("text", "").strip()
                    if item.get("phase") == "commentary":
                        progress(text)
                    elif item.get("phase") in (None,"final_answer"):
                        answer = text
                elif kind == "item.started" and item.get("type") == "command_execution":
                    with LOCK:
                        state["checks"] += 1
                        state["updated"] = time.time()
                elif kind in ("turn.failed", "error"):
                    hint = failure_hint(str(event.get("error") or event.get("message"))) or hint
            code = worker.wait()
        if code == 0 and answer:
            outcome, message = "Review result", answer
        else:
            message = hint or f"Codex exited with code {code} without a final report. Check the project before retrying."
    except Exception as exc:
        message = failure_hint(str(exc)) or f"Launcher error ({type(exc).__name__}). Check the Codex installation."
    finally:
        with LOCK:
            state.update(status=outcome, result=message, progress="", updated=time.time())
            save_report()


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
            state.update(status="Running", key=key, name=name, result="", started=time.time(),
                         updated=time.time(), progress="Starting Codex…", checks=0)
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
    restore_report()
    with server:
        server.timeout = 2
        webbrowser.open(ORIGIN+"/#next")
        while time.monotonic()-last_visit < 3600 or state["status"] == "Running":
            server.handle_request()


if __name__ == "__main__":
    main()
