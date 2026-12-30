// SPDX-License-Identifier: GPL-3.0-only
// Run with node tests/FocusBrowser.test.js. No browser, registry or network access.
"use strict";
const assert = require("node:assert/strict");
const fs = require("node:fs");
const path = require("node:path");
const vm = require("node:vm");
const dir = path.join(__dirname, "../browser/focus");
const manifest = JSON.parse(fs.readFileSync(path.join(dir, "manifest.json"), "utf8"));
const source = fs.readFileSync(path.join(dir, manifest.background.service_worker), "utf8");

async function run(before, after, action, unfocused = false) {
  const tab = {id: 54, windowId: 7, active: true, url: "https://www.youtube.com/watch?v=example", ...before};
  const window = {id: 7, type: "normal", focused: true};
  const noop = {addListener() {}};
  const closed = [], posted = [];
  let respond;
  const port = {
    onDisconnect: noop, onMessage: {addListener(fn) { respond = fn; }},
    postMessage(group) { posted.push(group); }, disconnect() {}
  };
  const chrome = {
    tabs: {
      query: async () => [tab], get: async () => ({...tab, ...after}),
      remove: async id => closed.push(id), onActivated: noop, onUpdated: noop, onRemoved: noop
    },
    windows: {
      getLastFocused: async () => window, get: async () => ({...window, focused: !unfocused}),
      onFocusChanged: noop
    },
    runtime: {
      connectNative(host) { assert.equal(host, "com.bruma.focus"); return port; },
      onInstalled: noop, onStartup: noop
    }
  };
  await vm.runInNewContext(source + "\ndetectar(0);", {chrome, URL, setTimeout() {}, clearTimeout() {}});
  if (respond) await respond(action);
  return {closed, posted};
}

(async () => {
  assert.deepEqual(await run({}, {}, 2), {closed: [54], posted: [2]});
  for (const url of ["https://youtube.com.invalid/", "http://youtube.com/", "https://example.org/"]) {
    assert.deepEqual(await run({url}, {}, 2), {closed: [], posted: []});
  }
  for (const flag of [{pinned: true}, {incognito: true}, {pendingUrl: "https://example.org/"}]) {
    assert.deepEqual((await run(flag, {}, 2)).posted, []);
    assert.deepEqual((await run({}, flag, 2)).closed, []);
  }
  for (const change of [{active: false}, {windowId: 8}, {url: "https://www.youtube.com/shorts/other"}])
    assert.deepEqual((await run({}, change, 2)).closed, []);
  for (const reply of [0, 1, 3, "2"]) assert.deepEqual((await run({}, {}, reply)).closed, []);
  assert.deepEqual((await run({}, {}, 2, true)).closed, []);
  assert.deepEqual(await run({url:"https://discord.com/channels/"}, {}, 1), {closed: [], posted: [4]});
  console.log("OK Focus extension, category boundaries, pinned tabs, navigation and focus changes");
})().catch(error => {console.error(error); process.exitCode = 1;});
