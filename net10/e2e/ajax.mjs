// Drives the unchanged MVC 5 page in a real browser: unobtrusive Ajax form post (with anti-forgery), Ajax.ActionLink, validation round trip.
import { chromium } from 'playwright';
const b = await chromium.launch(); const p = await b.newPage(); const out = [];
const ok = (name, cond) => { out.push(`${cond ? 'PASS' : 'FAIL'} ${name}`); };
p.on('pageerror', e => out.push('PAGE ERROR ' + e.message));
await p.goto('http://127.0.0.1:5080/');
ok('page script ran (section)', await p.evaluate(() => window.contosoReady === true));
await p.fill('#Name', 'Grace'); await p.fill('#Age', '85');
await p.click('#greet button[type=submit]');
await p.waitForSelector('#result :text("Grace")', { timeout: 5000 }).catch(() => {});
const r = await p.innerHTML('#result'); ok('Ajax.BeginForm posts and replaces #result', r.includes('Grace'));
ok('page did not navigate (stayed Ajax)', p.url() === 'http://127.0.0.1:5080/');
await p.fill('#Name', ''); await p.click('#greet button[type=submit]');
await p.waitForTimeout(800); ok('server validation errors shown via Ajax', (await p.innerHTML('#result')).includes('Name is required'));
await p.click('text=Load data'); await p.waitForTimeout(800);
const d = await p.innerText('#data'); ok('Ajax.ActionLink loads JSON into #data', d.includes('Item 1'));
console.log(out.join('\n')); await b.close();
