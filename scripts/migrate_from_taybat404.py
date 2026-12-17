#!/usr/bin/env python3
"""
Migrate all categories, products, specifications, prices, and images
from taybat404.ir (WooCommerce Store API) to tayyebatisho.ir (Shop.Api).
"""

import argparse
import getpass
import html
import io
import json
import os
import re
import sys
from typing import Any
from urllib.parse import quote, unquote, urlsplit, urlunsplit

import requests
from PIL import Image

SOURCE_API = "https://taybat404.ir/wp-json/wc/store/v1"
DEFAULT_TARGET_API = "https://api.tayyebatisho.ir/api/v1"

PERSIAN_TO_LATIN = {
    "ا": "a", "آ": "a", "أ": "a", "إ": "e",
    "ب": "b", "پ": "p", "ت": "t", "ث": "s",
    "ج": "j", "چ": "ch", "ح": "h", "خ": "kh",
    "د": "d", "ذ": "z", "ر": "r", "ز": "z",
    "ژ": "zh", "س": "s", "ش": "sh", "ص": "s",
    "ض": "z", "ط": "t", "ظ": "z", "ع": "a",
    "غ": "gh", "ف": "f", "ق": "gh", "ک": "k",
    "ك": "k", "گ": "g", "ل": "l", "م": "m",
    "ن": "n", "و": "v", "ه": "h", "ة": "h",
    "ی": "y", "ي": "y", "ئ": "y", "ء": "",
    "۰": "0", "۱": "1", "۲": "2", "۳": "3", "۴": "4",
    "۵": "5", "۶": "6", "۷": "7", "۸": "8", "۹": "9",
    "٠": "0", "١": "1", "٢": "2", "٣": "3", "٤": "4",
    "٥": "5", "٦": "6", "٧": "7", "٨": "8", "٩": "9",
    "\u200c": "-",
}


def make_ascii_slug(text: str, prefix: str, woo_id: int, max_len: int = 140) -> str:
    """Generate a valid lowercase ASCII slug matching ^[a-z0-9]+(?:-[a-z0-9]+)*$."""
    decoded = unquote(html.unescape(text or "")).strip().lower()
    out = []
    for ch in decoded:
        if ch in PERSIAN_TO_LATIN:
            out.append(PERSIAN_TO_LATIN[ch])
        elif "a" <= ch <= "z" or "0" <= ch <= "9":
            out.append(ch)
        else:
            out.append("-")
    slug = re.sub(r"-+", "-", "".join(out)).strip("-")
    if not slug or not re.match(r"^[a-z0-9]+(?:-[a-z0-9]+)*$", slug):
        slug = f"{prefix}-{woo_id}"
    if len(slug) > max_len:
        slug = slug[:max_len].strip("-")
    suffix = f"-{woo_id}"
    if len(slug) + len(suffix) <= max_len:
        slug = f"{slug}{suffix}"
    return slug


def strip_html(raw_html: str) -> str:
    if not raw_html:
        return ""
    text = re.sub(r"<[^>]+>", " ", raw_html)
    text = html.unescape(text)
    return re.sub(r"\s+", " ", text).strip()


def normalize_url(url: str) -> str:
    parts = urlsplit(url)
    path = quote(unquote(parts.path), safe="/")
    return urlunsplit((parts.scheme, parts.netloc, path, parts.query, parts.fragment))


def fetch_json_bom(session: requests.Session, url: str) -> Any:
    resp = session.get(url, timeout=25)
    resp.raise_for_status()
    return json.loads(resp.content.decode("utf-8-sig"))


def fetch_all_woo(session: requests.Session, endpoint: str) -> list[dict[str, Any]]:
    items: list[dict[str, Any]] = []
    page = 1
    while True:
        url = f"{SOURCE_API}/{endpoint}?per_page=100&page={page}"
        batch = fetch_json_bom(session, url)
        if not batch:
            break
        items.extend(batch)
        if len(batch) < 100:
            break
        page += 1
    return items


def download_as_webp(session: requests.Session, url: str, max_dim: int = 1600) -> tuple[bytes, str] | None:
    """Download an image URL and convert to clean WebP bytes for reliable upload."""
    safe_url = normalize_url(url)
    try:
        resp = session.get(safe_url, timeout=30)
        resp.raise_for_status()
        img = Image.open(io.BytesIO(resp.content))
        if img.mode not in ("RGB", "RGBA"):
            img = img.convert("RGBA" if "A" in img.getbands() else "RGB")
        if max(img.size) > max_dim:
            img.thumbnail((max_dim, max_dim), Image.Resampling.LANCZOS)
        buf = io.BytesIO()
        img.save(buf, format="WEBP", quality=85, method=6)
        return buf.getvalue(), "image/webp"
    except Exception as exc:
        print(f"    [WARN] Failed to download/convert image {safe_url}: {exc}")
        return None


def api_json(
    session: requests.Session,
    method: str,
    url: str,
    payload: Any = None,
) -> dict[str, Any]:
    resp = session.request(method, url, json=payload, timeout=30)
    if not resp.ok:
        raise RuntimeError(f"{method} {url} -> {resp.status_code}: {resp.text[:500]}")
    body = resp.json()
    if isinstance(body, dict) and body.get("isSuccess") is False:
        raise RuntimeError(f"{method} {url} failed: {body}")
    return body


def login_admin(session: requests.Session, target_api: str, email: str, password: str) -> str:
    body = api_json(
        session,
        "POST",
        f"{target_api}/auth/login",
        {"email": email, "password": password},
    )
    data = body.get("data") or {}
    token = data.get("accessToken")
    if not token:
        raise RuntimeError("Login succeeded but accessToken was missing in response.")
    session.headers["Authorization"] = f"Bearer {token}"
    return token


def main() -> int:
    parser = argparse.ArgumentParser(description="Migrate taybat404.ir -> tayyebatisho.ir")
    parser.add_argument("--target-api", default=DEFAULT_TARGET_API, help="Target Shop.Api base URL")
    parser.add_argument("--email", default=os.environ.get("SHOP_ADMIN_EMAIL", ""), help="Admin email")
    parser.add_argument("--password", default=os.environ.get("SHOP_ADMIN_PASSWORD", ""), help="Admin password")
    parser.add_argument("--dry-run", action="store_true", help="Only fetch and inspect source data")
    parser.add_argument("--limit", type=int, default=0, help="Limit number of products to migrate (0 = all)")
    args = parser.parse_args()

    src = requests.Session()
    src.headers["User-Agent"] = "ShopMigrator/1.0"

    print("1) Fetching categories and products from taybat404.ir ...")
    woo_cats = fetch_all_woo(src, "products/categories")
    woo_prods = fetch_all_woo(src, "products")
    if args.limit > 0:
        woo_prods = woo_prods[: args.limit]
    print(f"   Found {len(woo_cats)} categories and {len(woo_prods)} products.")

    if args.dry_run:
        print("\n[DRY RUN] Categories:")
        for c in woo_cats:
            print(f"  - [{c['id']}] {html.unescape(c['name'])} -> slug={make_ascii_slug(c['name'], 'cat', c['id'])}")
        print(f"\n[DRY RUN] Products ({len(woo_prods)}):")
        for p in woo_prods[:15]:
            price = int((p.get("prices") or {}).get("price") or 0)
            print(f"  - [{p['id']}] {html.unescape(p['name'])} | price={price} | imgs={len(p.get('images') or [])}")
        if len(woo_prods) > 15:
            print(f"  ... and {len(woo_prods) - 15} more.")
        return 0

    email = args.email.strip() or input("Admin Email for tayyebatisho.ir: ").strip()
    password = args.password or getpass.getpass("Admin Password: ")

    dst = requests.Session()
    dst.headers["User-Agent"] = "ShopMigrator/1.0"

    print(f"2) Logging in to {args.target_api} ...")
    login_admin(dst, args.target_api, email, password)
    print("   Login successful.")

    # Load existing categories
    existing_cats_resp = api_json(dst, "GET", f"{args.target_api}/admin/categories?includeInactive=true")
    existing_cats = existing_cats_resp.get("data") or []
    cat_by_name = {c["name"].strip(): c for c in existing_cats}
    cat_by_slug = {c["slug"].strip().lower(): c for c in existing_cats}

    # Sort WooCommerce categories parents-first
    woo_cats_sorted = sorted(woo_cats, key=lambda c: (0 if (c.get("parent") or 0) == 0 else 1, c["id"]))
    woo_cat_to_guid: dict[int, str] = {}

    print("3) Syncing categories ...")
    for idx, wc in enumerate(woo_cats_sorted):
        wc_id = wc["id"]
        name = html.unescape(wc["name"]).strip()
        if name in cat_by_name:
            target_cat = cat_by_name[name]
            woo_cat_to_guid[wc_id] = target_cat["id"]
            print(f"   [SKIP] Category '{name}' already exists ({target_cat['id']})")
            continue

        slug = make_ascii_slug(wc.get("slug") or name, "cat", wc_id, max_len=145)
        while slug in cat_by_slug:
            slug = f"{slug[:135]}-{wc_id}"

        parent_guid = woo_cat_to_guid.get(wc.get("parent") or 0)
        desc = strip_html(wc.get("description") or "") or None
        created = api_json(
            dst,
            "POST",
            f"{args.target_api}/admin/categories",
            {
                "name": name[:150],
                "slug": slug,
                "description": desc,
                "parentCategoryId": parent_guid,
                "displayOrder": idx + 10,
            },
        )["data"]
        cat_guid = created["id"]
        woo_cat_to_guid[wc_id] = cat_guid
        cat_by_name[name] = created
        cat_by_slug[slug] = created
        print(f"   [CREATED] Category '{name}' -> {cat_guid}")

        img_src = (wc.get("image") or {}).get("src")
        if img_src:
            webp_data = download_as_webp(src, img_src)
            if webp_data:
                raw_bytes, mime = webp_data
                up_resp = dst.post(
                    f"{args.target_api}/admin/categories/{cat_guid}/image",
                    files={"file": (f"{slug}.webp", raw_bytes, mime)},
                    timeout=30,
                )
                if up_resp.ok:
                    print(f"      Uploaded category image.")
                else:
                    print(f"      [WARN] Category image upload failed: {up_resp.status_code} {up_resp.text[:200]}")

    # Check default warehouse for initial stock
    default_warehouse_id = None
    try:
        wh_resp = api_json(dst, "GET", f"{args.target_api}/admin/inventory/warehouses?includeInactive=false")
        warehouses = wh_resp.get("data") or []
        if warehouses:
            default_warehouse_id = warehouses[0]["id"]
    except Exception as exc:
        print(f"   [WARN] Could not fetch warehouses: {exc}")

    # Load existing attributes (unified attributes + specifications)
    attr_by_key: dict[str, dict[str, Any]] = {}
    try:
        attrs_resp = api_json(dst, "GET", f"{args.target_api}/admin/attributes")
        for a in (attrs_resp.get("data") or []):
            attr_by_key[a["displayName"].strip().lower()] = a
            attr_by_key[a["name"].strip().lower()] = a
    except Exception as exc:
        print(f"   [WARN] Could not fetch attributes: {exc}")

    def resolve_spec_item(display_name: str, val_text: str, order_idx: int) -> dict[str, Any] | None:
        key = display_name.strip().lower()
        attr_obj = attr_by_key.get(key)
        if not attr_obj:
            attr_slug = make_ascii_slug(display_name, "attr", len(attr_by_key) + 1, max_len=95)
            created_attr = api_json(
                dst,
                "POST",
                f"{args.target_api}/admin/attributes",
                {
                    "name": attr_slug,
                    "displayName": display_name[:100],
                    "group": "مشخصات کلی",
                    "usageType": 0,  # Both (Specification + Variant)
                    "displayOrder": order_idx,
                    "initialValues": [val_text[:100]],
                },
            )["data"]
            attr_by_key[key] = created_attr
            attr_by_key[attr_slug] = created_attr
            attr_obj = created_attr

        if attr_obj.get("usageType") == 2:
            print(f"      [WARN] Attribute '{display_name}' is Variant-only (usageType=2); skipping specification.")
            return None

        values = attr_obj.get("values") or []
        val_norm = val_text.strip()
        val_obj = next((v for v in values if v["value"].strip() == val_norm), None)
        if not val_obj:
            val_obj = api_json(
                dst,
                "POST",
                f"{args.target_api}/admin/attributes/{attr_obj['id']}/values",
                {"value": val_norm[:100], "displayOrder": len(values)},
            )["data"]
            values.append(val_obj)
            attr_obj["values"] = values

        return {
            "attributeId": attr_obj["id"],
            "attributeValueId": val_obj["id"],
            "displayOrder": order_idx,
        }

    # Load existing products to keep script idempotent
    existing_prods_resp = api_json(dst, "GET", f"{args.target_api}/admin/products?pageNumber=1&pageSize=200")
    existing_items = ((existing_prods_resp.get("data") or {}).get("items")) or []
    prod_by_name = {p["name"].strip(): p for p in existing_items}
    prod_by_slug = {p["slug"].strip().lower(): p for p in existing_items}

    print("4) Migrating products ...")
    created_count = 0
    skipped_count = 0
    failed_count = 0

    for idx, wp in enumerate(woo_prods, start=1):
        wp_id = wp["id"]
        name = html.unescape(wp["name"]).strip()[:255]
        if name in prod_by_name:
            skipped_count += 1
            print(f"   [{idx}/{len(woo_prods)}] [SKIP] '{name}' already exists.")
            continue

        slug = make_ascii_slug(wp.get("slug") or name, "prod", wp_id, max_len=245)
        while slug in prod_by_slug:
            slug = f"{slug[:230]}-{wp_id}"

        prices = wp.get("prices") or {}
        price_val = int(prices.get("price") or 0)
        regular_val = int(prices.get("regular_price") or 0)
        compare_at = regular_val if regular_val > price_val else None

        full_desc = wp.get("description") or None
        short_desc = strip_html(wp.get("short_description") or "")
        if not short_desc and full_desc:
            short_desc = strip_html(full_desc)[:280]

        cat_ids = [
            woo_cat_to_guid[c["id"]]
            for c in (wp.get("categories") or [])
            if c.get("id") in woo_cat_to_guid
        ]
        primary_cat_id = cat_ids[0] if cat_ids else None

        try:
            prod_resp = None
            base_slug = slug
            for attempt in range(1, 10):
                try_slug = base_slug if attempt == 1 else f"{base_slug[:235]}-v{attempt}"
                try:
                    prod_resp = api_json(
                        dst,
                        "POST",
                        f"{args.target_api}/admin/products",
                        {
                            "name": name,
                            "slug": try_slug,
                            "basePrice": price_val,
                            "shortDescription": short_desc or None,
                            "fullDescription": full_desc,
                            "isFeatured": False,
                            "metaTitle": name,
                            "metaDescription": (short_desc[:160] if short_desc else name),
                            "categoryIds": cat_ids,
                            "primaryCategoryId": primary_cat_id,
                        },
                    )
                    slug = try_slug
                    break
                except RuntimeError as slug_err:
                    err_msg = str(slug_err)
                    if ("-> 500:" in err_msg or "-> 409:" in err_msg) and attempt < 9:
                        continue
                    raise
            assert prod_resp is not None
            prod_id = prod_resp["data"]["id"]

            # Create default variant (retry SKU if soft-deleted collision exists)
            raw_sku = re.sub(r"[^a-zA-Z0-9_-]", "", (wp.get("sku") or "").strip())
            base_sku = (raw_sku if raw_sku else f"TB-{wp_id}")[:90]
            var_resp = None
            for attempt in range(1, 10):
                try_sku = base_sku if attempt == 1 else f"{base_sku}-V{attempt}"
                try:
                    var_resp = api_json(
                        dst,
                        "POST",
                        f"{args.target_api}/admin/products/{prod_id}/variants",
                        {
                            "sku": try_sku[:100],
                            "price": price_val,
                            "compareAtPrice": compare_at,
                            "weightKg": 0,
                        },
                    )
                    break
                except RuntimeError as sku_err:
                    err_msg = str(sku_err)
                    if ("-> 500:" in err_msg or "-> 409:" in err_msg) and attempt < 9:
                        continue
                    raise
            assert var_resp is not None
            variant_id = var_resp["data"]["id"]

            # Receive initial stock if in stock in WooCommerce
            if wp.get("is_in_stock") and default_warehouse_id:
                try:
                    api_json(
                        dst,
                        "POST",
                        f"{args.target_api}/admin/inventory/stock/{variant_id}/receive?warehouseId={default_warehouse_id}",
                        {"quantity": 50, "reason": "Initial stock migrated from taybat404.ir"},
                    )
                except Exception as inv_exc:
                    print(f"      [WARN] Stock receive failed for '{name}': {inv_exc}")

            # Sync unified specifications from WooCommerce attributes
            specs = []
            s_order = 0
            for attr in (wp.get("attributes") or []):
                attr_name = html.unescape(attr.get("name") or "").strip()
                terms = [html.unescape(t.get("name") or "").strip() for t in (attr.get("terms") or []) if t.get("name")]
                if not attr_name or not terms:
                    continue
                for term_val in terms:
                    spec_item = resolve_spec_item(attr_name, term_val, s_order)
                    if spec_item:
                        specs.append(spec_item)
                        s_order += 1
            if specs:
                api_json(dst, "PUT", f"{args.target_api}/admin/products/{prod_id}/specifications", specs)

            # Download & upload images
            for img_idx, img_obj in enumerate(wp.get("images") or []):
                img_url = img_obj.get("src")
                if not img_url:
                    continue
                webp_data = download_as_webp(src, img_url)
                if not webp_data:
                    continue
                raw_bytes, mime = webp_data
                alt_text = html.unescape(img_obj.get("alt") or name)[:200]
                up_resp = dst.post(
                    f"{args.target_api}/admin/products/{prod_id}/images",
                    files={"file": (f"{slug}-{img_idx}.webp", raw_bytes, mime)},
                    data={
                        "altText": alt_text,
                        "isMain": "true" if img_idx == 0 else "false",
                        "displayOrder": str(img_idx),
                    },
                    timeout=30,
                )
                if not up_resp.ok:
                    print(f"      [WARN] Image {img_idx} upload failed: {up_resp.status_code}")

            # Publish product
            api_json(dst, "POST", f"{args.target_api}/admin/products/{prod_id}/publish")

            prod_by_name[name] = prod_resp["data"]
            prod_by_slug[slug] = prod_resp["data"]
            created_count += 1
            print(f"   [{idx}/{len(woo_prods)}] [OK] '{name}' (price={price_val}, imgs={len(wp.get('images') or [])})")
        except Exception as exc:
            failed_count += 1
            print(f"   [{idx}/{len(woo_prods)}] [ERR] '{name}': {exc}")

    print(f"\nDone! Created: {created_count}, Skipped: {skipped_count}, Failed: {failed_count}")
    return 0 if failed_count == 0 else 1


if __name__ == "__main__":
    sys.exit(main())
