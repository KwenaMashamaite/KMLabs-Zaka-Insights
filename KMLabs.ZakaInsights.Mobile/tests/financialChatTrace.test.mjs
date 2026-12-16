import assert from 'node:assert/strict';
import test from 'node:test';
import { ApiHttpError, validChatTraceReference } from '../src/shared/http/ApiHttpError.ts';

test('chat carries only a bounded support-safe reference', () => {
  const expected = '0123456789abcdef0123456789abcdef';
  assert.equal(new ApiHttpError('Chat failed', 500, expected).traceReference, expected);
  for (const value of [null, {}, '', '0123456789abcdef0123456789abcdef\n', '00000000000000000000000000000000', 'name@example.com', '<script>']) {
    assert.equal(validChatTraceReference(value), undefined);
  }
});
