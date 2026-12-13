import { JSDOM, VirtualConsole } from 'jsdom';
import fs from 'fs';
const vc = new VirtualConsole(); vc.on('jsdomError', e => console.log('ERR', e.message.slice(0,300)));
const src = fs.readFileSync(process.argv[2], 'utf8');
const dom = new JSDOM(`<html><body><script>${src}</script></body></html>`, { runScripts: 'dangerously', virtualConsole: vc });
console.log('jQuery type', typeof dom.window.jQuery, dom.window.jQuery && dom.window.jQuery.fn && dom.window.jQuery.fn.jquery);
