import assert from 'node:assert/strict';
import test from 'node:test';
import { sourceCitationUrl } from '../src/features/chat/viewmodels/sourceCitation.ts';

test('source citations are absolute HTTP(S) only, without credentials or mixed separators', () => {
  assert.equal(sourceCitationUrl('https://example.com/reports?a=1#p'), 'https://example.com/reports?a=1#p');
  assert.equal(sourceCitationUrl('http://example.com/'), 'http://example.com/');
  for (const value of ['javascript:alert(1)', 'file:///tmp/report', '//example.com', 'https://user@example.com', 'https://exa mple.com', 'https:/example.com']) {
    assert.equal(sourceCitationUrl(value), undefined);
  }
});
