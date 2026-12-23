#!/usr/bin/env python3
"""Prepare YŌHAKU art and fetch selected CC0 PBR maps from Poly Haven."""
from __future__ import annotations

import base64
import json
import pathlib
import subprocess
import time
import urllib.error
import urllib.request

ROOT = pathlib.Path(__file__).resolve().parents[1]
USER_AGENT = "YOHaku/0.2 (https://github.com/f1n7k/horror; iOS survival horror build)"
API = "https://api.polyhaven.com"
ASSETS = {
    "concrete": ("concrete", ("AO", "Diffuse", "nor_gl", "Rough", "Metal")),
    "metal_plate_02": ("metal_plate", ("AO", "Diffuse", "nor_gl", "Rough", "Metal")),
    "snow_02": ("snow_02", ("AO", "Diffuse", "nor_gl", "Rough", "Metal")),
    "rust_coarse_01": ("rust_coarse_01", ("AO", "Diffuse", "nor_gl", "Rough", "Metal")),
}


def get_bytes(url: str, attempts: int = 3) -> bytes:
    request = urllib.request.Request(url, headers={"User-Agent": USER_AGENT})
    last_error = None
    for attempt in range(attempts):
        try:
            with urllib.request.urlopen(request, timeout=45) as response:
                return response.read()
        except (urllib.error.URLError, TimeoutError) as error:
            last_error = error
            time.sleep(1.2 * (attempt + 1))
    raise RuntimeError(f"Unable to download {url}: {last_error}")


def prepare_icon() -> None:
    encoded_file = ROOT / "Assets" / "AppIcon.jpg.b64"
    if not encoded_file.exists():
        raise FileNotFoundError("Missing supplied icon data: Assets/AppIcon.jpg.b64")
    encoded = "".join(encoded_file.read_text(encoding="ascii").split())
    image_bytes = base64.b64decode(encoded, validate=True)
    source = ROOT / "Assets" / "icon-source.jpg"
    source.parent.mkdir(parents=True, exist_ok=True)
    source.write_bytes(image_bytes)

    catalog = ROOT / "Assets.xcassets"
    app_icon = catalog / "AppIcon.appiconset"
    artwork = catalog / "StationArtwork.imageset"
    app_icon.mkdir(parents=True, exist_ok=True)
    artwork.mkdir(parents=True, exist_ok=True)

    artwork_file = artwork / "StationArtwork.jpg"
    artwork_file.write_bytes(image_bytes)
    (artwork / "Contents.json").write_text(json.dumps({
        "images": [{"filename": "StationArtwork.jpg", "idiom": "universal"}],
        "info": {"author": "xcode", "version": 1}
    }, ensure_ascii=False, indent=2) + "\n", encoding="utf-8")

    icon_file = app_icon / "AppIcon.png"
    subprocess.run([
        "sips", "-s", "format", "png", "-z", "1024", "1024",
        str(source), "--out", str(icon_file)
    ], check=True, stdout=subprocess.DEVNULL)
    (app_icon / "Contents.json").write_text(json.dumps({
        "images": [{
            "filename": "AppIcon.png",
            "idiom": "universal",
            "platform": "ios",
            "size": "1024x1024"
        }],
        "info": {"author": "xcode", "version": 1}
    }, ensure_ascii=False, indent=2) + "\n", encoding="utf-8")
    source.unlink(missing_ok=True)
    print("Prepared supplied YOHaku icon and station menu artwork.")


def download_asset(asset_id: str, filename_prefix: str, channels: tuple[str, ...], output_dir: pathlib.Path) -> int:
    try:
        metadata = json.loads(get_bytes(f"{API}/files/{asset_id}").decode("utf-8"))
    except Exception as error:
        print(f"WARNING: Poly Haven metadata unavailable for {asset_id}: {error}")
        return 0

    downloaded = 0
    role_names = {"AO": "ao", "Diffuse": "albedo", "nor_gl": "normal", "Rough": "roughness", "Metal": "metalness"}
    for channel in channels:
        channel_data = next(
            (value for key, value in metadata.items() if key.lower() == channel.lower()),
            None
        )
        if not isinstance(channel_data, dict):
            continue
        resolution = channel_data.get("1k") or channel_data.get("2k") or channel_data.get("4k")
        if not isinstance(resolution, dict):
            continue
        extension = next(
            (ext for ext in ("jpg", "png") if isinstance(resolution.get(ext), dict)),
            None
        )
        if extension is None:
            continue
        url = resolution[extension].get("url")
        if not url:
            continue
        destination = output_dir / f"{filename_prefix}_{role_names[channel]}.{extension}"
        if destination.exists() and destination.stat().st_size > 1024:
            downloaded += 1
            continue
        try:
            payload = get_bytes(url)
            if len(payload) < 1024:
                raise RuntimeError("downloaded file is unexpectedly small")
            destination.write_bytes(payload)
            downloaded += 1
            print(f"Downloaded {destination.name}: {len(payload) // 1024} KiB")
        except Exception as error:
            print(f"WARNING: unable to fetch {asset_id}/{channel}: {error}")
    return downloaded


def main() -> None:
    prepare_icon()
    texture_dir = ROOT / "Resources" / "Textures"
    texture_dir.mkdir(parents=True, exist_ok=True)
    count = 0
    for asset_id, (filename_prefix, channels) in ASSETS.items():
        count += download_asset(asset_id, filename_prefix, channels, texture_dir)
    print(f"Poly Haven PBR maps available: {count}")
    print("Authored fallback materials are used when a remote texture is unavailable.")


if __name__ == "__main__":
    main()
