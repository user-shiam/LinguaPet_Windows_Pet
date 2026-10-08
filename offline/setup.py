"""Build-time downloads only. The installed application never invokes this script."""
import hashlib
import json
from pathlib import Path
import subprocess
import sys
import urllib.request
import zipfile

ROOT = Path(__file__).resolve().parent.parent
RUNTIME = ROOT / "OfflineRuntime"
CACHE = ROOT / ".offline-downloads"
MANIFEST = []


def fetch(url, name):
    CACHE.mkdir(exist_ok=True)
    path = CACHE / name
    if not path.exists():
        print("Downloading", name, flush=True)
        request = urllib.request.Request(url, headers={"User-Agent": "LinguaPet-build/2.0"})
        partial = path.with_suffix(path.suffix + ".part")
        with urllib.request.urlopen(request, timeout=120) as response, partial.open("wb") as output:
            while block := response.read(1024 * 1024):
                output.write(block)
        partial.replace(path)
    MANIFEST.append({"file": name, "source": url, "sha256": hashlib.sha256(path.read_bytes()).hexdigest()})
    return path


def extract(path, destination):
    destination.mkdir(parents=True, exist_ok=True)
    with zipfile.ZipFile(path) as archive:
        if sum(entry.file_size for entry in archive.infolist()) > 2 * 1024 ** 3:
            raise ValueError("Archive exceeds the extraction size limit")
        for entry in archive.infolist():
            target = (destination / entry.filename).resolve()
            if not target.is_relative_to(destination.resolve()):
                raise ValueError("Unsafe archive path")
            if (entry.external_attr >> 16) & 0o170000 == 0o120000:
                raise ValueError("Archive symlinks are not allowed")
        archive.extractall(destination)


def main():
    py = RUNTIME / "python"
    extract(fetch("https://www.python.org/ftp/python/3.13.12/python-3.13.12-embed-amd64.zip", "python.zip"), py)
    (py / "python313._pth").write_text("python313.zip\n.\nLib/site-packages\nimport site\n", encoding="utf-8")
    subprocess.run([sys.executable, "-m", "pip", "install", "--disable-pip-version-check", "--upgrade", "--no-compile", "--target", str(py / "Lib/site-packages"),
                    "--python-version", "3.13", "--platform", "win_amd64", "--only-binary=:all:",
                    "piper-tts==1.8.0", "ctranslate2==4.8.2", "sentencepiece==0.2.1", "onnxruntime==1.30.0", "numpy==2.5.3", "pathvalidate==3.3.1", "pyyaml==6.0.3", "flatbuffers==25.12.19", "packaging==26.3", "protobuf==7.36.2"], check=True)
    voices = {"en": "en/en_US/ljspeech/medium/en_US-ljspeech-medium", "de": "de/de_DE/thorsten/medium/de_DE-thorsten-medium"}
    for language, voice in voices.items():
        folder = RUNTIME / "voices" / language
        folder.mkdir(parents=True, exist_ok=True)
        for extension in (".onnx", ".onnx.json"):
            source = fetch("https://huggingface.co/rhasspy/piper-voices/resolve/main/" + voice + extension, language + extension)
            (folder / ("voice" + extension)).write_bytes(source.read_bytes())
        card = fetch("https://huggingface.co/rhasspy/piper-voices/resolve/main/" + voice.rsplit("/", 1)[0] + "/MODEL_CARD", language + "-MODEL_CARD")
        (folder / "MODEL_CARD").write_bytes(card.read_bytes())
    for pair in ("en_de", "de_en"):
        path = fetch("https://argos-net.com/v1/translate-" + pair + "-1_3.argosmodel", pair + ".argosmodel")
        extract(path, RUNTIME / "translations" / pair)
    extract(fetch("https://raw.githubusercontent.com/nltk/nltk_data/gh-pages/packages/corpora/wordnet.zip", "wordnet.zip"), RUNTIME / "dictionaries")
    extract(fetch("https://www.openthesaurus.de/export/OpenThesaurus-Textversion.zip", "thesaurus.zip"), RUNTIME / "dictionaries" / "german")
    licenses = RUNTIME / "licenses"
    licenses.mkdir(exist_ok=True)
    for name, url in {
        "Piper-GPL-3.0.txt": "https://raw.githubusercontent.com/OHF-Voice/piper1-gpl/main/COPYING",
        "Argos-MIT.txt": "https://raw.githubusercontent.com/argosopentech/argos-translate/master/LICENSE",
        "OpenThesaurus-CC-BY-SA-4.0.txt": "https://creativecommons.org/licenses/by-sa/4.0/legalcode.txt",
    }.items():
        (licenses / name).write_bytes(fetch(url, name).read_bytes())
    # Keep matching source beside the GPL engine when distributing this build.
    source = fetch("https://files.pythonhosted.org/packages/source/p/piper-tts/piper_tts-1.8.0.tar.gz", "piper-source-1.8.0.tar.gz")
    (licenses / source.name).write_bytes(source.read_bytes())
    (RUNTIME / "download-manifest.json").write_text(json.dumps(MANIFEST, indent=2), encoding="utf-8")
    (RUNTIME / "requirements-installed.txt").write_text(subprocess.check_output([str(py / "python.exe"), "-c", "import importlib.metadata as m; print('\\n'.join(sorted(d.metadata['Name']+'=='+d.version for d in m.distributions())))"], text=True), encoding="utf-8")
    print("Offline runtime ready:", RUNTIME, flush=True)


if __name__ == "__main__":
    main()
