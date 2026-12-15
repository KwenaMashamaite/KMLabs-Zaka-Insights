import assert from 'node:assert/strict';
import test from 'node:test';
import { addPickedUploadFiles, maxUploadFiles, queueFileType } from '../src/features/uploads/models/uploadQueue.ts';

const file = (uri, name, mimeType, size = 100) => ({ uri, name, mimeType, size });

test('queue accepts PDF and CSV only in their own modes, including valid generic Android MIME values', () => {
  assert.equal(queueFileType('statements', file('one', 'Statement.PDF', 'application/octet-stream')), 'application/pdf');
  assert.equal(queueFileType('transactions', file('two', 'export.csv', 'text/plain')), 'text/csv');
  assert.equal(queueFileType('payslips', file('three', 'export.csv', 'text/csv')), null);
  assert.equal(queueFileType('transactions', file('four', 'export.csv', 'image/jpeg')), null);
  assert.equal(queueFileType('payslips', file('five', 'slip.pdf', 'application/pdf', 0)), null);
});

test('a new selection preserves the queue, skips invalid and duplicate URIs, and enforces 20 files', () => {
  const previous = [file('kept', 'kept.pdf', 'application/pdf')];
  const choices = [previous[0], file('bad', 'bad.csv', 'text/csv'),
    ...Array.from({ length: maxUploadFiles + 1 }, (_, index) => file(String(index), 'same-name.pdf', null))];
  const result = addPickedUploadFiles(previous, choices, 'statements');
  assert.equal(previous.length, 1);
  assert.equal(result.queue.length, 20);
  assert.equal(result.queue[0], previous[0]);
  assert.equal(result.rejected, 1);
  assert.equal(result.duplicates, 1);
  assert.equal(result.excess, 2);
  assert.equal(result.queue[1].mimeType, 'application/pdf');
});
