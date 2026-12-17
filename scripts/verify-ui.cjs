const puppeteer = require('F:/BarnameNevisi/Shop/src/admin/node_modules/puppeteer-core');
const path = require('path');
const fs = require('fs');

const chromePath = 'C:\\Program Files\\Google\\Chrome\\Application\\chrome.exe';
const outDir = path.resolve(__dirname, '../docs/screenshots/redesign');

async function run() {
  console.log('1. Authenticating with Backend API...');
  const loginRes = await fetch('http://127.0.0.1:5000/api/v1/auth/login', {
    method: 'POST',
    headers: { 'Content-Type': 'application/json' },
    body: JSON.stringify({ email: 'admin@shop.local', password: 'Admin@123456' })
  }).then(r => r.json());

  if (!loginRes.isSuccess) {
    throw new Error('API Login failed: ' + JSON.stringify(loginRes));
  }

  const token = loginRes.data.accessToken;
  const user = loginRes.data.user;
  console.log('Logged in as:', user.email, 'Role:', user.roles[0]);

  console.log('2. Launching Headless Chrome from:', chromePath);
  const browser = await puppeteer.launch({
    executablePath: chromePath,
    headless: 'new',
    args: ['--no-sandbox', '--disable-setuid-sandbox', '--window-size=1440,900']
  });

  const page = await browser.newPage();
  await page.setViewport({ width: 1440, height: 900 });

  // Inject token into localStorage
  console.log('3. Injecting auth tokens into browser localStorage...');
  await page.goto('http://127.0.0.1:3001/', { waitUntil: 'domcontentloaded' });
  await page.evaluate((t, u) => {
    localStorage.setItem('admin_token', t);
    localStorage.setItem('admin_user', JSON.stringify(u));
  }, token, user);

  // Navigate to Products page
  console.log('4. Navigating to http://127.0.0.1:3001/products...');
  await page.goto('http://127.0.0.1:3001/products', { waitUntil: 'networkidle2' });
  await page.waitForSelector('.fm-table tbody tr.product-row', { timeout: 15000 });
  await new Promise(r => setTimeout(r, 1500));

  // Screenshot 1: Desktop Products Table
  console.log('Capturing Screenshot 1: Desktop Products Table...');
  await page.screenshot({ path: path.join(outDir, '01-products-desktop.png'), fullPage: false });

  // 5. Expand Filters
  console.log('5. Testing Toolbar: Expanding Filters...');
  const filterBtns = await page.$$('button');
  for (const btn of filterBtns) {
    const text = await page.evaluate(el => el.textContent, btn);
    if (text.includes('فیلترها')) {
      await btn.click();
      break;
    }
  }
  await new Promise(r => setTimeout(r, 800));

  // Screenshot 2: Toolbar Filters Expanded
  console.log('Capturing Screenshot 2: Filter Toolbar Expanded...');
  await page.screenshot({ path: path.join(outDir, '02-products-filtered-desktop.png'), fullPage: false });

  // 6. Test Create Product Modal
  console.log('6. Opening Create Product modal...');
  const allBtns = await page.$$('button');
  for (const btn of allBtns) {
    const text = await page.evaluate(el => el.textContent, btn);
    if (text.includes('افزودن محصول جدید')) {
      await btn.click();
      break;
    }
  }
  await page.waitForSelector('.v-dialog', { timeout: 5000 });
  await new Promise(r => setTimeout(r, 1200));

  // Screenshot 3: Product Editor Tab 1 (Main info)
  console.log('Capturing Screenshot 3: Product Editor Create Modal (Main Info)...');
  await page.screenshot({ path: path.join(outDir, '03-product-editor-desktop.png'), fullPage: false });

  // Switch to Tab 2 (قیمت و موجودی)
  console.log('Switching to Tab 2 (Price & Stock)...');
  const tabs = await page.$$('.v-tab');
  if (tabs.length >= 2) {
    await tabs[1].click();
    await new Promise(r => setTimeout(r, 800));
    await page.screenshot({ path: path.join(outDir, '03b-editor-price-inventory.png'), fullPage: false });
  }

  // Switch to Tab 3 (تصاویر)
  console.log('Switching to Tab 3 (Images)...');
  if (tabs.length >= 3) {
    await tabs[2].click();
    await new Promise(r => setTimeout(r, 800));
    await page.screenshot({ path: path.join(outDir, '03c-editor-images.png'), fullPage: false });
  }

  // Switch to Tab 4 (مشخصات و تنوع‌ها)
  console.log('Switching to Tab 4 (Specifications & Variants)...');
  if (tabs.length >= 4) {
    await tabs[3].click();
    await new Promise(r => setTimeout(r, 800));
    await page.screenshot({ path: path.join(outDir, '03d-editor-specs-variants.png'), fullPage: false });
  }

  // Switch to Tab 5 (سئو)
  console.log('Switching to Tab 5 (SEO)...');
  if (tabs.length >= 5) {
    await tabs[4].click();
    await new Promise(r => setTimeout(r, 800));
    await page.screenshot({ path: path.join(outDir, '03e-editor-seo.png'), fullPage: false });
  }

  // Close modal
  const dialogBtns = await page.$$('.v-dialog button');
  for (const btn of dialogBtns) {
    const text = await page.evaluate(el => el.textContent, btn);
    if (text.includes('انصراف')) {
      await btn.click();
      break;
    }
  }
  await new Promise(r => setTimeout(r, 1000));

  // 7. Open Edit on Existing Product
  console.log('7. Testing Edit Modal on Existing Product (Row 1)...');
  const editBtns = await page.$$('.product-row button[title="ویرایش کالا"]');
  if (editBtns.length > 0) {
    await editBtns[0].click();
    await page.waitForSelector('.v-dialog', { timeout: 5000 });
    await new Promise(r => setTimeout(r, 1500));
    console.log('Capturing Screenshot 4: Existing Product Edit with Live Data...');
    await page.screenshot({ path: path.join(outDir, '04-product-edit-existing.png'), fullPage: false });

    // Close edit modal
    for (const btn of await page.$$('.v-dialog button')) {
      const text = await page.evaluate(el => el.textContent, btn);
      if (text.includes('انصراف')) {
        await btn.click();
        break;
      }
    }
    await new Promise(r => setTimeout(r, 1000));
  }

  // 8. Mobile Viewport (390 x 844)
  console.log('8. Testing Mobile Viewport (390x844)...');
  await page.setViewport({ width: 390, height: 844 });
  await page.goto('http://127.0.0.1:3001/products', { waitUntil: 'networkidle2' });
  await page.waitForSelector('.fm-table tbody tr.product-row', { timeout: 10000 });
  await new Promise(r => setTimeout(r, 1500));

  console.log('Capturing Screenshot 5: Mobile Products Table...');
  await page.screenshot({ path: path.join(outDir, '05-products-mobile.png'), fullPage: false });

  // Open Create in Mobile
  console.log('Opening Create Modal in mobile...');
  const mobileCreateBtn = await page.$('.header-actions button:last-child');
  if (mobileCreateBtn) {
    await mobileCreateBtn.click();
    await page.waitForSelector('.v-dialog', { timeout: 8000 });
    await new Promise(r => setTimeout(r, 1200));

    console.log('Capturing Screenshot 6: Mobile Product Editor...');
    await page.screenshot({ path: path.join(outDir, '06-product-editor-mobile.png'), fullPage: false });

    // Close modal in mobile
    for (const btn of await page.$$('.v-dialog button')) {
      const text = await page.evaluate(el => el.textContent, btn);
      if (text.includes('انصراف')) {
        await btn.click();
        break;
      }
    }
    await new Promise(r => setTimeout(r, 1000));
  }

  // 9. Delete Confirmation Dialog
  console.log('9. Testing Delete Confirm Dialog...');
  await page.setViewport({ width: 1440, height: 900 });
  const delBtns = await page.$$('.product-row button[title="حذف کالا"]');
  if (delBtns.length > 0) {
    await delBtns[0].click();
    await page.waitForSelector('.v-dialog', { timeout: 5000 });
    await new Promise(r => setTimeout(r, 1000));
    console.log('Capturing Screenshot 7: Delete Confirmation Dialog...');
    await page.screenshot({ path: path.join(outDir, '07-delete-confirm-dialog.png'), fullPage: false });

    // Close confirm modal
    for (const btn of await page.$$('.v-dialog button')) {
      const text = await page.evaluate(el => el.textContent, btn);
      if (text.includes('انصراف')) {
        await btn.click();
        break;
      }
    }
    await new Promise(r => setTimeout(r, 1000));
  }

  // 10. Capture Other Redesigned Admin Pages
  console.log('10. Capturing screenshots for all other redesigned admin modules...');
  const pagesToCapture = [
    { name: '08-dashboard-desktop.png', url: 'http://127.0.0.1:3001/dashboard' },
    { name: '09-categories-desktop.png', url: 'http://127.0.0.1:3001/categories' },
    { name: '10-brands-desktop.png', url: 'http://127.0.0.1:3001/brands' },
    { name: '11-inventory-desktop.png', url: 'http://127.0.0.1:3001/inventory' },
    { name: '12-orders-desktop.png', url: 'http://127.0.0.1:3001/orders' },
    { name: '13-customers-desktop.png', url: 'http://127.0.0.1:3001/customers' },
    { name: '14-attributes-desktop.png', url: 'http://127.0.0.1:3001/attributes' },
    { name: '15-promotions-desktop.png', url: 'http://127.0.0.1:3001/promotions' },
    { name: '16-reviews-desktop.png', url: 'http://127.0.0.1:3001/reviews' },
    { name: '17-shipping-desktop.png', url: 'http://127.0.0.1:3001/shipping' },
    { name: '18-payments-desktop.png', url: 'http://127.0.0.1:3001/payments' }
  ];

  for (const item of pagesToCapture) {
    console.log(`Navigating to ${item.url} -> ${item.name}...`);
    await page.goto(item.url, { waitUntil: 'networkidle2' });
    await new Promise(r => setTimeout(r, 1500));
    await page.screenshot({ path: path.join(outDir, item.name), fullPage: false });
  }

  await browser.close();
  console.log('Verification script completed successfully! All screenshots saved in:', outDir);
}

run().catch(err => {
  console.error('Error during verification:', err);
  process.exit(1);
});
