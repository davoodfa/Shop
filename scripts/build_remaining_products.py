#!/usr/bin/env python3
"""
Downloads remaining products from Wikimedia Commons, crops/resizes to 600x600 WebP,
distributes to uploads folders, and updates manifest.json.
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

USER_AGENT = "TazehChinGroceryApp/1.0 (contact: info@tazehchin.local; CC educational demo)"

ROOT_DIR = os.path.abspath(os.path.join(os.path.dirname(__file__), ".."))
SEED_DIR = os.path.join(ROOT_DIR, "seed-assets")
API_UPLOADS = os.path.join(ROOT_DIR, "src", "Shop.Api", "wwwroot", "uploads")
STOREFRONT_UPLOADS = os.path.join(ROOT_DIR, "src", "storefront", "public", "uploads")

for sub in ["categories", "brands", "banners", "articles", "products"]:
    os.makedirs(os.path.join(SEED_DIR, sub), exist_ok=True)
    os.makedirs(os.path.join(API_UPLOADS, sub), exist_ok=True)
    os.makedirs(os.path.join(STOREFRONT_UPLOADS, sub), exist_ok=True)

manifest_path = os.path.join(SEED_DIR, "manifest.json")
if os.path.exists(manifest_path):
    try:
        with open(manifest_path, "r", encoding="utf-8") as f:
            manifest = json.load(f)
    except Exception:
        manifest = []
else:
    manifest = []

manifest_dict = {item.get("slug"): item for item in manifest}

def clean_html(raw):
    if not raw:
        return ""
    import re
    return re.sub(r'<.*?>', '', raw).strip()

def search_wikimedia(query, retries=3):
    params = {
        "action": "query",
        "format": "json",
        "generator": "search",
        "gsrsearch": query,
        "gsrnamespace": 6,
        "gsrlimit": 4,
        "prop": "imageinfo",
        "iiprop": "url|size|mime|extmetadata"
    }
    url = "https://commons.wikimedia.org/w/api.php?" + urllib.parse.urlencode(params)
    for attempt in range(retries):
        try:
            req = urllib.request.Request(url, headers={"User-Agent": USER_AGENT})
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
                        meta = info.get("extmetadata", {})
                        return {
                            "url": info.get("url"),
                            "title": p.get("title"),
                            "license": meta.get("LicenseShortName", {}).get("value", "CC BY-SA / Public Domain"),
                            "artist": clean_html(meta.get("Artist", {}).get("value", "Wikimedia Contributor")),
                            "width": info.get("width"),
                            "height": info.get("height")
                        }
        except Exception as e:
            time.sleep(0.5 * (attempt + 1))
    return None

def download_bytes(url, retries=3):
    for attempt in range(retries):
        try:
            req = urllib.request.Request(url, headers={"User-Agent": USER_AGENT})
            with urllib.request.urlopen(req, timeout=20) as resp:
                return resp.read()
        except Exception:
            time.sleep(0.5 * (attempt + 1))
    return None

def process_and_save(img_bytes, rel_path, target_w, target_h, meta_info):
    try:
        im = Image.open(io.BytesIO(img_bytes))
        if im.mode in ("RGBA", "LA", "P"):
            bg = Image.new("RGB", im.size, (255, 255, 255))
            if im.mode == "RGBA":
                bg.paste(im, mask=im.split()[3])
                im = bg
            else:
                im = im.convert("RGB")
        elif im.mode != "RGB":
            im = im.convert("RGB")

        orig_w, orig_h = im.size
        target_aspect = target_w / target_h
        orig_aspect = orig_w / orig_h

        if orig_aspect > target_aspect:
            new_w = int(orig_h * target_aspect)
            offset_x = (orig_w - new_w) // 2
            im = im.crop((offset_x, 0, offset_x + new_w, orig_h))
        else:
            new_h = int(orig_w / target_aspect)
            offset_y = (orig_h - new_h) // 2
            im = im.crop((0, offset_y, orig_w, offset_y + new_h))

        im = im.resize((target_w, target_h), Image.Resampling.LANCZOS)

        dest_seed = os.path.join(SEED_DIR, rel_path)
        dest_api = os.path.join(API_UPLOADS, rel_path)
        dest_sf = os.path.join(STOREFRONT_UPLOADS, rel_path)

        im.save(dest_seed, format="WEBP", quality=85, method=6)
        shutil.copyfile(dest_seed, dest_api)
        shutil.copyfile(dest_seed, dest_sf)

        file_size = os.path.getsize(dest_seed)
        entry = {
            "entity": meta_info.get("entity", "Product"),
            "slug": meta_info.get("slug"),
            "name": meta_info.get("name"),
            "alt": meta_info.get("alt"),
            "localPath": f"/uploads/{rel_path}",
            "dimensions": f"{target_w}x{target_h}",
            "format": "WebP",
            "sizeBytes": file_size,
            "sourceUrl": meta_info.get("sourceUrl", "Wikimedia Commons"),
            "sourceTitle": meta_info.get("sourceTitle", ""),
            "license": meta_info.get("license", "CC BY / Public Domain"),
            "attribution": meta_info.get("artist", "Wikimedia Commons Contributor"),
            "timestampUtc": time.strftime("%Y-%m-%dT%H:%M:%SZ", time.gmtime())
        }
        manifest_dict[meta_info.get("slug")] = entry
        print(f"  [OK] {rel_path} ({file_size//1024} KB)")
        return True
    except Exception as ex:
        print(f"  [ERROR processing] {rel_path}: {ex}", file=sys.stderr)
        return False

# All 102 Products with clean, concise queries:
ALL_PRODUCTS = [
    # 1. fresh-fruits
    ("red-apple-damavand", "سیب سرخ دماوند", "سیب سرخ دستچین دماوند", "red apple"),
    ("premium-banana", "موز وارداتی ممتاز", "موز خوشه درشت طلایی", "banana bunch"),
    ("thomson-orange", "پرتقال تامسون شمال", "پرتقال تامسون مازندران", "orange fruit"),
    ("clementine-tangerine", "نارنگی کلمنتین محلی", "نارنگی شیرین کلمنتین", "clementine mandarin"),
    ("sweet-lemon-jahrom", "لیمو شیرین جهرم", "لیمو شیرین باغات جهرم", "sweet lime fruit"),
    ("kiwi-hayward", "کیوی هایوارد ممتاز", "کیوی هایوارد تالش", "kiwi fruit"),
    ("pomegranate-saveh", "انار یاقوتی ساوه", "انار یاقوتی دانه سرخ ساوه", "pomegranate fruit"),
    ("watermelon-minab", "هندوانه تازه میناب", "هندوانه سرخ میناب", "watermelon slice"),

    # 2. fresh-vegetables
    ("greenhouse-cucumber", "خیار گلخانه‌ای رسمی", "خیار قلمی گلخانه‌ای", "cucumber vegetable"),
    ("fresh-tomato", "گوجه‌فرنگی بوته‌ای تازه", "گوجه‌فرنگی سرخ بوته‌ای", "tomato fruit"),
    ("cleaned-potato", "سیب‌زمینی پشندی پاک‌شده", "سیب‌زمینی پاک‌شده اردبیل", "potato raw"),
    ("yellow-onion", "پیاز زرد مرغوب", "پیاز زرد مجلسی", "yellow onion"),
    ("red-onion", "پیاز سرخ سالادی", "پیاز سرخ سالادی", "red onion"),
    ("iceberg-lettuce", "کاهو پیچ رسمی تازه", "کاهو سالادی پیچ تازه", "iceberg lettuce"),
    ("washed-carrot", "هویج فرنگی شسته‌شده", "هویج فرنگی پاک‌شده", "fresh carrots"),
    ("button-mushroom-pack", "قارچ دکمه‌ای بسته ۴۰۰ گرمی", "قارچ سفید دکمه‌ای تازه", "button mushroom"),

    # 3. dairy-and-eggs
    ("kalleh-lowfat-milk-1l", "شیر کم‌چرب ۱.۵٪ کاله ۱ لیتر", "شیر پاستوریزه کم‌چرب کاله", "milk bottle"),
    ("kalleh-whole-milk-1l", "شیر پرچرب ۳٪ کاله ۱ لیتر", "شیر کامل پرچرب کاله", "milk glass"),
    ("kalleh-seven-yogurt-900g", "ماست همزده سون کاله ۹۰۰ گرم", "ماست همزده سون کاله", "yogurt bowl"),
    ("choopan-greek-yogurt-900g", "ماست یونانی پرپروتئین چوپان ۹۰۰ گرم", "ماست یونانی چکیده چوپان", "greek yogurt"),
    ("pegah-white-cheese-400g", "پنیر سفید ایرانی پگاه ۴۰۰ گرم", "پنیر سفید پگاه", "feta cheese"),
    ("mihan-butter-100g", "کره پاستوریزه حیوانی میهن ۱۰۰ گرم", "کره حیوانی میهن", "butter block"),
    ("kalleh-cream-200ml", "خامه صبحانه صورتی کاله ۲۰۰ میلی‌لیتر", "خامه صبحانه پاکتی کاله", "clotted cream"),
    ("kalleh-mint-doogh-1-5l", "دوغ محلی نعناع کاله ۱.۵ لیتر", "دوغ نعناعی کاله", "ayran mint"),
    ("traditional-tabriz-cheese", "پنیر سنتی لیقوان تبریز ۵۰۰ گرم", "پنیر سنتی لیقوان", "swiss cheese holes"),
    ("fresh-eggs-pack-20", "تخم‌مرغ تازه‌چین شسته‌شده بسته ۲۰ عددی", "تخم‌مرغ شسته‌شده تازه", "eggs carton"),

    # 4. meat-and-poultry
    ("fresh-chicken-thigh-1kg", "ران مرغ کشتار روز تازه پاک‌شده", "ران مرغ پاک‌شده کشتار روز", "chicken thighs raw"),
    ("boneless-chicken-breast-1kg", "سینه مرغ بدون استخوان پاک‌شده", "سینه مرغ بی‌استخوان تازه", "chicken breast raw"),
    ("fresh-chicken-fillet-900g", "فیله مرغ ممتاز تازه ۹۰۰ گرم", "فیله سینه مرغ نرم", "chicken tenders raw"),
    ("ground-meat-mix-1kg", "گوشت چرخ‌کرده مخلوط ۱ کیلوگرم", "گوشت چرخ‌کرده تازه", "ground beef minced"),
    ("beef-tenderloin-1kg", "گوشت راسته گوساله پاک‌شده ۱ کیلوگرم", "راسته گوساله پاک‌شده", "beef steak raw"),
    ("lamb-leg-1kg", "ران گوسفندی بدون چربی ۱ کیلوگرم", "ران گوسفندی پرواری", "lamb leg meat"),
    ("lamb-stew-meat-1kg", "گوشت خورشتی گوسفندی تازه ۱ کیلوگرم", "گوشت خورشتی لقمه‌ای", "stew meat raw"),
    ("lamb-neck-1kg", "گردن گوسفندی ممتاز ۱ کیلوگرم", "گردن گوسفندی با استخوان", "lamb chops raw"),

    # 5. fish-and-seafood
    ("fresh-trout-1kg", "ماهی قزل‌آلا تازه پاک‌شده ۱ کیلوگرم", "ماهی قزل‌آلا رنگین‌کمان", "trout fish raw"),
    ("salmon-fillet-500g", "فیله سالمون نروژی ۵۰۰ گرم", "فیله سالمون صورتی", "salmon fillet raw"),
    ("sea-shrimp-cleaned-500g", "میگو دریایی خلیج فارس پاک‌شده ۵۰۰ گرم", "میگوی پاک‌شده خلیج فارس", "shrimp raw peeled"),
    ("tilapia-fillet-900g", "فیله ماهی تیلاپیا ۹۰۰ گرم", "فیله تیلاپیا بدون استخوان", "tilapia fillet"),
    ("caspian-white-fish-1kg", "ماهی سفید خزر شکم‌خالی ۱ کیلوگرم", "ماهی سفید دریای خزر", "white fish raw whole"),
    ("king-croaker-fillet-1kg", "فیله ماهی شیر خلیج فارس ۱ کیلوگرم", "استیک ماهی شیر جنوب", "fish steak raw"),

    # 6. bread-and-bakery
    ("french-baguette-bread", "نان باگت سنتی فرانسوی", "نان باگت برشته", "baguette bread"),
    ("seven-grain-toast-bread", "نان تست هفت‌غله طلایی ۴۰۰ گرم", "نان تست هفت‌غله سبوس‌دار", "toast bread sliced"),
    ("traditional-taftoon-pack", "نان تافتون سنتی تازه بسته ۵ عددی", "نان تافتون سنتی تنوری", "pita bread"),
    ("traditional-lavash-pack", "نان لواش سنتی بسته ۱۰ عددی", "نان لواش سنتی نازک", "flatbread naan"),
    ("mihan-banana-cake", "کیک صبحانه مغزدار موزی میهن", "کیک صبحانه موزی میهن", "sponge cake muffin"),
    ("butter-croissant-pack-2", "کرواسان فرانسوی کره‌ای بسته ۲ عددی", "کرواسان کره‌ای برشته", "croissant pastry"),
    ("creme-biscuit-box", "بیسکویت پذیرایی کرمدار کاکائویی", "بیسکویت کرمدار کاکائویی", "sandwich cookie"),
    ("chocolate-walnut-cookie-pack", "کوکی شکلاتی گردویی بسته ۴ عددی", "کوکی شکلاتی گردویی خانگی", "chocolate chip cookie"),

    # 7. rice-and-grains
    ("tabiat-hashemi-rice-5kg", "برنج طارم هاشمی درجه یک طبیعت ۵ کیلوگرم", "برنج طارم هاشمی طبیعت", "white rice grains"),
    ("golestan-demsiah-rice-5kg", "برنج دمسیاه اصیل گلستان ۵ کیلوگرم", "برنج دمسیاه اصیل گلستان", "basmati rice"),
    ("khatereh-indian-rice-10kg", "برنج باسماتی هندی خاطره ۱۰ کیلوگرم", "برنج دانه بلند خاطره", "long grain rice"),
    ("golestan-fajr-rice-5kg", "برنج فجر معطر گلستان ۵ کیلوگرم", "برنج فجر گلستان", "raw rice heap"),
    ("oat-flakes-500g", "جو دوسر پرک ارگانیک ۵۰۰ گرم", "جو دوسر پرک ارگانیک", "rolled oats bowl"),
    ("golestan-rolled-barley-500g", "جو پرک سوپی گلستان ۵۰۰ گرم", "جو پرک سوپی گلستان", "barley flakes"),
    ("hulled-wheat-900g", "گندم پوست‌کنده حلیم ۹۰۰ گرم", "گندم پوست‌کنده حلیم", "wheat grains"),
    ("barley-bulgur-900g", "بلغور جو و گندم ۹۰۰ گرم", "بلغور گندم و جو", "bulgur grains"),

    # 8. legumes-and-nuts
    ("golestan-green-lentils-900g", "عدس سبز درشت پاک‌شده گلستان ۹۰۰ گرم", "عدس سبز درشت گلستان", "green lentils"),
    ("golestan-pinto-beans-900g", "لوبیا چیتی دست‌چین گلستان ۹۰۰ گرم", "لوبیا چیتی دست‌چین گلستان", "pinto beans"),
    ("golestan-split-peas-900g", "لپه تبریزی آذرشهر گلستان ۹۰۰ گرم", "لپه تبریزی گلستان", "split peas yellow"),
    ("golestan-chickpeas-900g", "نخود آبگوشتی کرمانشاه گلستان ۹۰۰ گرم", "نخود آبگوشتی گلستان", "chickpeas garbanzo"),
    ("golestan-kidney-beans-900g", "لوبیا قرمز قلمی گلستان ۹۰۰ گرم", "لوبیا قرمز قلمی گلستان", "red kidney beans"),
    ("salted-akbari-pistachio-500g", "پسته اکبری اعلا شور ۵۰۰ گرم", "پسته اکبری شور خندان", "pistachio nuts"),
    ("tuyserkan-walnut-kernels-500g", "مغز گردو تویسرکان اعلا ۵۰۰ گرم", "مغز گردو تویسرکان", "walnut kernels"),
    ("raw-cashews-400g", "بادام هندی خام درجه یک ۴۰۰ گرم", "بادام هندی خام درشت", "cashew nuts"),

    # 9. pasta-and-canned
    ("zar-spaghetti-1-2-700g", "ماکارونی اسپاگتی ۱.۲ زر ماکارون ۷۰۰ گرم", "اسپاگتی ۱.۲ زر ماکارون", "spaghetti dry"),
    ("zar-farfalle-pasta-500g", "ماکارونی فرمی پروانه‌ای زر ماکارون ۵۰۰ گرم", "پاستا پروانه‌ای زر ماکارون", "farfalle pasta"),
    ("zar-penne-rigate-500g", "پاستا پنه ریگاته زر ماکارون ۵۰۰ گرم", "پاستا پنه ریگاته زر ماکارون", "penne pasta"),
    ("tabiat-tomato-paste-800g", "رب گوجه‌فرنگی طبیعت قوطی ۸۰۰ گرم", "رب گوجه‌فرنگی طبیعت", "tomato paste"),
    ("tabiat-tuna-olive-oil-180g", "کنسرو تن ماهی در روغن زیتون طبیعت ۱۸۰ گرم", "کنسرو تن ماهی طبیعت", "canned tuna"),
    ("tabiat-sweet-corn-400g", "کنسرو ذرت شیرین طبیعت ۴۰۰ گرم", "کنسرو ذرت شیرین طبیعت", "canned corn"),
    ("tabiat-green-peas-400g", "کنسرو نخود فرنگی طبیعت ۴۰۰ گرم", "کنسرو نخود فرنگی طبیعت", "green peas canned"),
    ("tabiat-baked-beans-mushroom", "کنسرو لوبیا چیتی با قارچ طبیعت ۴۲۰ گرم", "خوراک لوبیا چیتی با قارچ طبیعت", "baked beans"),

    # 10. beverages
    ("damavand-mineral-water-1-5l", "آب معدنی دماوند بطری ۱.۵ لیتر", "آب معدنی دماوند", "mineral water bottle"),
    ("sunich-pulp-orange-juice-1l", "آب پرتقال طبیعی پالپ‌دار سن‌ایچ ۱ لیتر", "آب پرتقال پالپ‌دار سن‌ایچ", "orange juice glass"),
    ("sunich-sour-cherry-juice-1l", "آب آلبالو طبیعی سن‌ایچ ۱ لیتر", "آب آلبالو طبیعی سن‌ایچ", "cherry juice"),
    ("coca-cola-bottle-1-5l", "نوشابه گازدار کوکاکولا بطری ۱.۵ لیتر", "نوشابه کوکاکولا بطری", "cola glass"),
    ("golestan-ceylon-tea-metal-500g", "چای سیلان قوطی فلزی گلستان ۵۰۰ گرم", "چای سیلان قوطی گلستان", "black tea cup"),
    ("golestan-earl-grey-tea-500g", "چای ارل گری هندوستان گلستان ۵۰۰ گرم", "چای ارل گری گلستان", "earl grey tea"),
    ("shams-classic-malt-1l", "ماءالشعیر کلاسیک شمس بطری ۱ لیتر", "ماءالشعیر مالت شمس", "malt drink glass"),
    ("sunich-sekanjabin-syrup-1l", "شربت سکنجبین سنتی سن‌ایچ ۱ لیتر", "شربت سکنجبین سنتی سن‌ایچ", "lemonade mint drink"),

    # 11. snacks-and-sweets
    ("kalleh-dark-chocolate-78-100g", "شکلات تلخ ۷۸٪ کاله بار ۱۰۰ گرم", "شکلات دارک ۷۸٪ کاله", "dark chocolate bar"),
    ("farmand-hazelnut-spread-350g", "شکلات صبحانه فندقی فرمند ۳۵۰ گرم", "شکلات صبحانه فندقی فرمند", "hazelnut spread"),
    ("cheetoz-golden-curls-100g", "پفک طلایی چی‌توز ۱۰۰ گرم", "پفک نمکی چی‌توز", "cheese puffs"),
    ("cheetoz-kettle-sea-salt-110g", "چیپس کتل نمک دریایی چی‌توز ۱۱۰ گرم", "چیپس سیب‌زمینی چی‌توز", "potato chips bowl"),
    ("saghetalaei-wheat-biscuit-200g", "بیسکویت ساقه طلایی مینو ۲۰۰ گرم", "بیسکویت ساقه طلایی مینو", "digestive biscuit"),
    ("mino-banana-wafer-150g", "ویفر موزی مینو ۱۵۰ گرم", "ویفر موزی مینو", "wafer biscuit"),
    ("five-sugarfree-gum", "آدامس بدون قند موزی فایو ۱۵ عددی", "آدامس استیک بدون قند", "chewing gum pack"),
    ("haribo-goldbears-80g", "پاستیل میوه‌ای خرسی هاریبو ۸۰ گرم", "پاستیل خرسی هاریبو", "gummy bears"),

    # 12. frozen-foods
    ("ba-french-fries-frozen-750g", "سیب‌زمینی خلال نیمه‌آماده منجمد ب.آ ۷۵۰ گرم", "سیب‌زمینی خلال منجمد ب.آ", "french fries golden"),
    ("frozen-traditional-falafel-900g", "فلافل سنتی منجمد آماده طبخ ۹۰۰ گرم", "فلافل سنتی آماده طبخ", "falafel balls"),
    ("ba-beef-burger-90-pack4", "همبرگر ۹۰٪ گوشت قرمز ممتاز ب.آ بسته ۴ عددی", "همبرگر ۹۰٪ گوشت ب.آ", "beef burger patty"),
    ("frozen-green-fava-beans-500g", "باقلا سبز پاک‌شده منجمد ۵۰۰ گرم", "باقلا سبز پوست‌کنده", "fava beans green"),
    ("frozen-sweet-corn-400g", "ذرت شیرین منجمد آماده ۴۰۰ گرم", "ذرت شیرین منجمد", "sweet corn bowl"),
    ("mihan-vanilla-icecream-1kg", "بستنی وانیلی سنتی زعفرانی میهن ۱ کیلوگرم", "بستنی وانیلی میهن", "vanilla ice cream scoop"),

    # 13. detergents-and-hygiene
    ("pril-lemon-dishwashing-1000g", "مایع ظرفشویی لیمویی پریل ۱۰۰۰ گرم", "مایع ظرفشویی لیمویی پریل", "dishwashing liquid soap"),
    ("persil-dishwasher-gel-1000ml", "ژل ماشین ظرفشویی طلایی پرسیل ۱۰۰۰ میلی‌لیتر", "ژل ماشین ظرفشویی پرسیل", "dishwasher detergent"),
    ("persil-hand-wash-powder-500g", "پودر لباسشویی دستی پرسیل ۵۰۰ گرم", "پودر لباسشویی دستی پرسیل", "washing powder laundry"),
    ("active-general-laundry-2-5l", "مایع لباسشویی جنرال اکتیو ۲.۵ لیتر", "مایع لباسشویی جنرال اکتیو", "laundry detergent bottle"),
    ("softlan-creamy-handwash-400g", "مایع دستشویی کرمی پروتئینه سافتلن ۴۰۰ گرم", "مایع دستشویی کرمی سافتلن", "hand soap bottle pump"),
    ("softlan-fabric-softener-1l", "نرم‌کننده حوله و لباس بنفش سافتلن ۱ لیتر", "نرم‌کننده حوله و لباس سافتلن", "fabric softener"),
    ("teno-facial-tissue-box-200", "دستمال کاغذی جعبه‌ای ۲۰۰ برگ تنو", "دستمال کاغذی جعبه‌ای تنو", "tissue box facial"),
    ("domestos-thick-bleach-750ml", "مایع سفیدکننده غلیظ دامستوس ۷۵۰ میلی‌لیتر", "سفیدکننده غلیظ دامستوس", "bleach spray bottle")
]

def main():
    print("=== Processing Products Pipeline ===")
    completed = 0
    skipped = 0
    failed = 0

    for slug, fa_name, alt_text, query in ALL_PRODUCTS:
        rel_path = f"products/{slug}.webp"
        dest_seed = os.path.join(SEED_DIR, rel_path)

        if os.path.exists(dest_seed) and os.path.getsize(dest_seed) > 1024:
            skipped += 1
            continue

        print(f"Fetching '{slug}' (query: '{query}')...")
        res = search_wikimedia(query)
        if not res:
            # Fallback single word
            first_word = query.split()[0]
            res = search_wikimedia(first_word)

        if res:
            data = download_bytes(res["url"])
            if data:
                meta = {
                    "entity": "Product",
                    "slug": slug,
                    "name": fa_name,
                    "alt": alt_text,
                    "sourceUrl": res["url"],
                    "sourceTitle": res["title"],
                    "license": res["license"],
                    "artist": res["artist"]
                }
                if process_and_save(data, rel_path, 600, 600, meta):
                    completed += 1
                else:
                    failed += 1
            else:
                print(f"  [FAIL download] {res['url']}")
                failed += 1
        else:
            print(f"  [NOT FOUND] query: {query}")
            failed += 1

        time.sleep(0.15)

    # Save manifest
    with open(manifest_path, "w", encoding="utf-8") as f:
        json.dump(list(manifest_dict.values()), f, ensure_ascii=False, indent=2)

    print(f"\nDone: {completed} downloaded, {skipped} existing/skipped, {failed} failed.")
    print(f"Manifest items: {len(manifest_dict)}")

if __name__ == "__main__":
    main()
