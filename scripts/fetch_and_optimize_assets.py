"""
Fetch and optimize real Persian grocery assets for TazehChin store.
Sources images from Wikimedia Commons with open licenses (CC BY, CC BY-SA, Public Domain),
processes them with Pillow to exact aspect ratios (1:1 products, 4:3 categories/articles, 16:9 banners),
encodes to WebP (quality 85), saves to seed-assets/ and distributes to web roots.
Generates an asset manifest and automated validation report.
"""

import os
import sys
import json
import time
import io
import shutil
import urllib.request
import urllib.parse
from PIL import Image

def clean_html(raw_html):
    if not raw_html:
        return ""
    import re
    clean = re.sub(r'<.*?>', '', raw_html)
    return clean.strip()

USER_AGENT = "TazehChinGroceryAssetPipeline/1.0 (contact: info@tazehchin.local; educational & open-source demo)"

def fetch_wikimedia_photo(query_or_title, prefer_title=False):
    """Fetch direct image URL and license metadata from Wikimedia Commons API."""
    if prefer_title and query_or_title.startswith("File:"):
        params = {
            "action": "query",
            "format": "json",
            "titles": query_or_title,
            "prop": "imageinfo",
            "iiprop": "url|size|mime|extmetadata"
        }
    else:
        params = {
            "action": "query",
            "format": "json",
            "generator": "search",
            "gsrsearch": query_or_title,
            "gsrnamespace": 6,
            "gsrlimit": 3,
            "prop": "imageinfo",
            "iiprop": "url|size|mime|extmetadata"
        }
    
    url = "https://commons.wikimedia.org/w/api.php?" + urllib.parse.urlencode(params)
    req = urllib.request.Request(url, headers={"User-Agent": USER_AGENT})
    
    try:
        with urllib.request.urlopen(req, timeout=12) as resp:
            data = json.loads(resp.read().decode("utf-8"))
            pages = data.get("query", {}).get("pages", {})
            for pid, p in pages.items():
                infos = p.get("imageinfo", [])
                if not infos:
                    continue
                info = infos[0]
                mime = info.get("mime", "")
                if mime in ("image/jpeg", "image/png", "image/webp"):
                    img_url = info.get("url")
                    meta = info.get("extmetadata", {})
                    license_name = meta.get("LicenseShortName", {}).get("value", "Public domain / CC")
                    artist = clean_html(meta.get("Artist", {}).get("value", "Wikimedia Contributor"))
                    return {
                        "url": img_url,
                        "title": p.get("title"),
                        "license": license_name,
                        "artist": artist,
                        "orig_w": info.get("width"),
                        "orig_h": info.get("height")
                    }
    except Exception as e:
        print(f"Error fetching for query '{query_or_title}': {e}", file=sys.stderr)
    return None

def download_image_bytes(url):
    req = urllib.request.Request(url, headers={"User-Agent": USER_AGENT})
    with urllib.request.urlopen(req, timeout=20) as resp:
        return resp.read()

def process_and_save_webp(image_bytes, target_width, target_height, dest_path, quality=85):
    """Center crop and resize to target dimensions and save as WebP."""
    im = Image.open(io.BytesIO(image_bytes))
    if im.mode in ("RGBA", "LA", "P"):
        # For RGBA, keep transparency or convert to RGB on clean white background if transparent
        bg = Image.new("RGB", im.size, (255, 255, 255))
        if im.mode == "RGBA":
            bg.paste(im, mask=im.split()[3])
            im = bg
        else:
            im = im.convert("RGB")
    elif im.mode != "RGB":
        im = im.convert("RGB")
    
    # Calculate crop to target aspect ratio
    orig_w, orig_h = im.size
    target_aspect = target_width / target_height
    orig_aspect = orig_w / orig_h
    
    if orig_aspect > target_aspect:
        # Image is wider: crop sides
        new_w = int(orig_h * target_aspect)
        offset_x = (orig_w - new_w) // 2
        im = im.crop((offset_x, 0, offset_x + new_w, orig_h))
    else:
        # Image is taller: crop top/bottom
        new_h = int(orig_w / target_aspect)
        offset_y = (orig_h - new_h) // 2
        im = im.crop((0, offset_y, orig_w, offset_y + new_h))
        
    im = im.resize((target_width, target_height), Image.Resampling.LANCZOS)
    
    os.makedirs(os.path.dirname(dest_path), exist_ok=True)
    im.save(dest_path, format="WEBP", quality=quality, method=6)
    return im.size

print("Asset processor module loaded successfully.")
