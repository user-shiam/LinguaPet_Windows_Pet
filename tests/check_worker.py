"""Smoke checks for the worker's defensive boundaries without downloading anything."""
import importlib.util
from pathlib import Path
import socket
import sys

spec = importlib.util.spec_from_file_location("worker", Path(__file__).resolve().parent.parent / "offline" / "worker.py")
worker = importlib.util.module_from_spec(spec)
spec.loader.exec_module(worker)
for action in (lambda: socket.socket(), lambda: socket.create_connection(("example.com", 443)), lambda: socket.getaddrinfo("example.com", 443)):
    try:
        action()
        raise AssertionError("Network was permitted")
    except PermissionError:
        pass
for request in ({"language": "fr", "text": "hello"}, {"language": "en", "text": "x" * 2001}, {"language": "de", "text": ""}):
    try:
        worker.validate(request)
        raise AssertionError("Invalid input accepted")
    except ValueError:
        pass
assert worker.validate({"language": "de", "text": "  Straße  "}) == "Straße"
print("Offline socket and input checks passed")
