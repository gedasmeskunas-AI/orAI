import test from 'node:test';
import assert from 'node:assert/strict';
import { readFileSync } from 'node:fs';
import { createPublicKey, verify } from 'node:crypto';

const text = path => readFileSync(new URL('../' + path, import.meta.url), 'utf8');
const signingTool = text('tools/sign-update.mjs');
const spki = signingTool.match(/Buffer.from\('([A-Za-z0-9+/=]+)', 'base64'/)[1];
const key = createPublicKey({ format: 'der', type: 'spki', key: Buffer.from(spki, 'base64') });

for (const [platform, path] of Object.entries({
  mac: 'macos/Sources/ReleaseInfo.swift',
  windows: 'windows/ReleaseInfo.cs',
  android: 'android/app/src/main/java/lt/orai/live/ReleaseInfo.kt',
})) {
  test(platform + ' client trusts its published record and rejects tampering', () => {
    const source = text(path);
    assert.ok(source.includes(spki));
    assert.ok(source.includes('https://raw.githubusercontent.com/gedasmeskunas-AI/orAI/main/updates/' + platform + '.txt'));
    const [message, signature, end] = text('updates/' + platform + '.txt').split('\n');
    assert.equal(end, '');
    const fields = message.split('|');
    assert.equal(fields.length, 6);
    assert.equal(fields[0], 'orAI');
    assert.equal(fields[1], platform);
    assert.match(fields[2], /^[1-9][0-9]{0,8}$/);
    assert.match(fields[3], /^\d+\.\d+\.\d+(-beta\.\d+)?$/);
    assert.ok(+fields[4] > 0 && +fields[4] <= 200000000);
    assert.match(fields[5], /^[a-f0-9]{64}$/);
    const valid = value => verify('sha256', Buffer.from(value), key, Buffer.from(signature, 'base64'));
    assert.equal(valid(message), true);
    assert.equal(valid(message + '0'), false);
  });
}
