import assert from 'node:assert/strict';
import test from 'node:test';
import { AppError } from '../src/shared/errors/AppError.ts';
import { errorFromHttpStatus, errorMessageOf, requestFailureToAppError, toAppError } from '../src/shared/errors/errors.ts';
import { errorPresentation } from '../src/shared/feedback/errorPresentation.ts';
import { LoadController } from '../src/shared/feedback/LoadController.ts';
import { runUploadBatch, queueAfterUpload } from '../src/features/uploads/services/uploadBatch.ts';

test('HTTP failures remain distinct, even on an offline device after a response arrived', () => {
  const kinds = {400:'validation',401:'sessionExpired',403:'forbidden',404:'notFound',408:'timeout',
    409:'conflict',422:'validation',429:'rateLimited',500:'server',502:'unavailable',503:'unavailable'};
  for (const [status, kind] of Object.entries(kinds)) {
    assert.equal(toAppError({statusCode: Number(status)}, true).kind, kind);
  }
  assert.equal(errorFromHttpStatus(401, 'Wrong password.', {authenticated:false}).kind, 'validation');
  assert.equal(requestFailureToAppError(new TypeError('Network request failed'), true).kind, 'offline');
  assert.equal(requestFailureToAppError(new TypeError('Network request failed'), false).kind, 'network');
  assert.equal(requestFailureToAppError(new SyntaxError('Invalid JSON'), false).kind, 'unexpected');
  assert.equal(errorMessageOf(new DOMException('Cancellation detail', 'AbortError')), '');
  assert.equal(toAppError(new DOMException('deadline exceeded', 'TimeoutError')).kind, 'timeout');
});

test('business messages are preserved without disclosing developer details or credentials', () => {
  assert.equal(errorFromHttpStatus(400, 'Choose a valid budget category.').message, 'Choose a valid budget category.');
  for (const text of ['https://private.example.internal/path', 'System.AccessViolationException: at Api.Handler()',
    'Authorization: Bearer a-private-token', 'password=reallyprivate', '/home/alice/private', 'HTTP 500']) {
    assert.notEqual(errorFromHttpStatus(400, text).message, text);
    assert.notEqual(errorFromHttpStatus(500, text).message, text);
  }
  assert.match(errorPresentation(new AppError('offline'), undefined, true).message, /last loaded results/);
  assert.equal(errorPresentation(new AppError('offline')).icon, 'wifi-off');
  assert.equal(errorPresentation(new AppError('network')).icon, 'cloud-off');
  assert.equal(errorPresentation(new AppError('sessionRecoveredRetry')).icon, 'info');
});

test('reconnect retries only active read failures, retaining the message while busy', async () => {
  let calls = 0;
  let complete;
  const read = new LoadController(async () => {
    if (++calls === 1) throw new AppError('offline');
    return new Promise(resolve => { complete = resolve; });
  });
  await read.activate();
  const recovery = read.reconnect();
  assert.equal(read.getSnapshot().failure.kind, 'offline');
  assert.equal(read.getSnapshot().activity, 'initial');
  assert.equal(read.refresh(), recovery);
  await Promise.resolve();
  complete(['restored']);
  await recovery;
  assert.deepEqual(read.getSnapshot(), {data:['restored'], failure:null, activity:'idle'});
  await read.reconnect();
  read.deactivate();
  await read.reconnect();
  assert.equal(calls, 2);

  let denied = 0;
  const locked = new LoadController(async () => { denied++; throw new AppError('forbidden'); });
  await locked.activate();
  await locked.reconnect();
  assert.equal(denied, 1);
  assert.equal(locked.getSnapshot().data, undefined);
});

test('cancelling an initial read produces neither an empty result nor a failure', async () => {
  const read = new LoadController(async () => { throw new AppError('cancelled'); });
  await read.activate();
  assert.deepEqual(read.getSnapshot(), {data:undefined, failure:null, activity:'idle'});
});

test('upload expiration, forbidden access and unauthenticated write replay produce truthful outcomes', async () => {
  const files = [{uri:'one', name:'first.pdf'}, {uri:'two', name:'second.pdf'}];
  for (const kind of ['sessionExpired', 'sessionRecoveredRetry', 'forbidden', 'offline', 'timeout', 'rateLimited']) {
    const sent = [];
    const rows = await runUploadBatch(files, new AbortController().signal, async file => {
      sent.push(file.uri);
      throw new AppError(kind);
    }, () => undefined);
    assert.deepEqual(sent, ['one']);
    assert.match(rows[0].message, new RegExp(new AppError(kind).message.split('.')[0]));
    assert.equal(rows[1].state, 'not-started');
    if (rows[0].state === 'uncertain') assert.deepEqual(queueAfterUpload(files, rows).map(({uri}) => uri), ['two']);
  }
});
