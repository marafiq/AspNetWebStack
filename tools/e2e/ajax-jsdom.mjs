// Loads the unchanged MVC 5 page from the .NET 10 host into jsdom, runs the page's own jQuery + jquery.unobtrusive-ajax,
// and drives Ajax.BeginForm (with anti-forgery) and Ajax.ActionLink against the live server.
import { JSDOM, VirtualConsole } from 'jsdom';
const base = 'http://127.0.0.1:5080/'; const out = []; const ok = (n, c) => out.push(`${c ? 'PASS' : 'FAIL'} ${n}`);
const vc = new VirtualConsole(); vc.on('jsdomError', e => out.push('PAGE ERROR ' + e.message));
const dom = await JSDOM.fromURL(base, { runScripts: 'dangerously', resources: 'usable', virtualConsole: vc, pretendToBeVisual: true });
const w = dom.window; await new Promise(r => w.addEventListener('load', r));
const wait = async (f, ms = 5000) => { const t = Date.now(); while (Date.now() - t < ms) { if (f()) return true; await new Promise(r => setTimeout(r, 50)); } return false; };
ok('page scripts ran (jQuery + section)', !!w.jQuery && w.contosoReady === true);
const $ = w.jQuery; $('#Name').val('Grace'); $('#Age').val('85');
$('#greet').trigger('submit');
ok('Ajax.BeginForm posts with anti-forgery token and replaces #result', await wait(() => $('#result').html().includes('Grace')));
ok('no full-page navigation', w.location.href === base);
$('#Name').val(''); $('#greet').trigger('submit');
ok('validation errors come back into #result', await wait(() => $('#result').html().includes('Name is required')));
let got = null; $(w.document).ajaxComplete((e, xhr, o) => { if (o.url.includes('/Home/Data')) got = xhr.responseText; });
$('a:contains("Load data")')[0].click();
// jquery.unobtrusive-ajax parses a JSON reply into an object (same as on IIS), so check the round trip itself.
ok('Ajax.ActionLink calls the action by Ajax and gets its JSON', await wait(() => got && JSON.parse(got).items[1].Name === 'Item 1'));
console.log(out.join("\n")); w.close(); if (out.some(l => l.startsWith("FAIL"))) process.exitCode = 1;
