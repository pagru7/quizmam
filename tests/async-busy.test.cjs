const { createBusyTracker } = require('../src/Quizmam.Api/wwwroot/async-busy.js');
const assert = require('node:assert/strict');
const test = require('node:test');

test('prevents duplicate concurrent execution for the same key', async () => {
  const tracker = createBusyTracker();
  let calls = 0;
  let resolveFirst;

  const first = tracker.runExclusive('save-collection', () => {
    calls += 1;
    return new Promise((resolve) => {
      resolveFirst = resolve;
    });
  });

  assert.equal(tracker.isBusy('save-collection'), true);
  assert.equal(tracker.getPendingCount(), 1);

  const duplicate = await tracker.runExclusive('save-collection', () => {
    calls += 1;
    return 'second';
  });

  assert.equal(duplicate, undefined);
  assert.equal(calls, 1);

  resolveFirst('first');
  const firstResult = await first;

  assert.equal(firstResult, 'first');
  assert.equal(tracker.isBusy('save-collection'), false);
  assert.equal(tracker.getPendingCount(), 0);
});

test('allows independent keys to run concurrently and tracks pending count', async () => {
  const counts = [];
  const tracker = createBusyTracker({
    onCountChange: (count) => counts.push(count),
  });

  let resolveA;
  let resolveB;

  const taskA = tracker.runExclusive('a', () => new Promise((r) => { resolveA = r; }));
  const taskB = tracker.runExclusive('b', () => new Promise((r) => { resolveB = r; }));

  assert.equal(tracker.getPendingCount(), 2);

  resolveA('ok-a');
  await taskA;
  assert.equal(tracker.getPendingCount(), 1);

  resolveB('ok-b');
  await taskB;
  assert.equal(tracker.getPendingCount(), 0);
  assert.deepEqual(counts, [1, 2, 1, 0]);
});

test('clears busy state and decrements pending count when task rejects', async () => {
  const counts = [];
  const tracker = createBusyTracker({
    onCountChange: (count) => counts.push(count),
  });

  await assert.rejects(
    tracker.runExclusive('failing', async () => {
      throw new Error('boom');
    }),
    /boom/,
  );

  assert.equal(tracker.isBusy('failing'), false);
  assert.equal(tracker.getPendingCount(), 0);
  assert.deepEqual(counts, [1, 0]);
});
