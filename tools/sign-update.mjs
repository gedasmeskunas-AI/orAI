import { readFileSync, writeFileSync } from 'node:fs';
import { basename } from 'node:path';
import { createHash, createPublicKey, sign, verify } from 'node:crypto';

// Keep the private key outside this checkout. Only a public key ships with orAI.
const publicKey = createPublicKey({ format: 'der', type: 'spki', key: Buffer.from('MFkwEwYHKoZIzj0CAQYIKoZIzj0DAQcDQgAEBiG8kyXdVW4L6t9yCyx1JWmUc3P1x5DNjzso87CPB4LOIErmMJjPRviXlN3okx7VZ+fQSDVOlP9wVwLgT4ehSg==', 'base64') });
const [platform, number, version, path, keyPath] = process.argv.slice(2);
const assets = new Map([['mac','orAI-macOS-universal.zip'],['windows','orAI-Windows-x64.exe'],['android','orAI-Live-Wallpaper.apk']]);
if (!keyPath || !assets.has(platform) || basename(path) !== assets.get(platform) ||
    !/^[1-9]\d{0,8}$/.test(number) || !/^\d+\.\d+\.\d+(-beta\.\d+)?$/.test(version))
  throw Error('Expected platform, build number, version, release asset path and private key path');
const file = readFileSync(path);
if (!file.length || file.length > 200000000) throw Error('Invalid size');
const digest = createHash('sha256').update(file).digest('hex');
const message = Buffer.from(['orAI', platform, number, version, file.length, digest].join('|'));
const signature = sign('sha256', message, readFileSync(keyPath));
if (!verify('sha256', message, publicKey, signature)) throw Error('Wrong signing key');
writeFileSync(new URL('../updates/' + platform + '.txt',import.meta.url), message + '\n' + signature.toString('base64') + '\n');
console.log(message.toString());
