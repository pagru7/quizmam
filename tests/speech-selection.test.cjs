const { isPolishLanguage, selectWordToSpeak } = require('../src/Quizmam.Api/wwwroot/speech-selection.js');
const assert = require('node:assert/strict');
const test = require('node:test');

test('detects Polish language names case-insensitively', () => {
  assert.equal(isPolishLanguage('Polski'), true);
  assert.equal(isPolishLanguage('Polish'), true);
  assert.equal(isPolishLanguage('pl-PL'), true);
  assert.equal(isPolishLanguage('Angielski'), false);
  assert.equal(isPolishLanguage('English'), false);
  assert.equal(isPolishLanguage(''), false);
});

test('always speaks the non-Polish target word in Polski -> Angielski collections regardless of direction', () => {
  const pair = { sourceText: 'kot', targetText: 'cat' };
  const collection = { sourceLanguage: 'Polski', targetLanguage: 'Angielski' };

  assert.deepEqual(
    selectWordToSpeak(pair, collection, 'source-to-target'),
    { text: 'cat', language: 'Angielski' },
  );
  assert.deepEqual(
    selectWordToSpeak(pair, collection, 'target-to-source'),
    { text: 'cat', language: 'Angielski' },
  );
});

test('always speaks the non-Polish source word in Angielski -> Polski collections regardless of direction', () => {
  const pair = { sourceText: 'cat', targetText: 'kot' };
  const collection = { sourceLanguage: 'Angielski', targetLanguage: 'Polski' };

  assert.deepEqual(
    selectWordToSpeak(pair, collection, 'source-to-target'),
    { text: 'cat', language: 'Angielski' },
  );
  assert.deepEqual(
    selectWordToSpeak(pair, collection, 'target-to-source'),
    { text: 'cat', language: 'Angielski' },
  );
});

test('always speaks the non-Polish word for other foreign languages paired with Polski', () => {
  const pair = { sourceText: 'Hund', targetText: 'pies' };
  const collection = { sourceLanguage: 'Niemiecki', targetLanguage: 'Polski' };

  assert.deepEqual(
    selectWordToSpeak(pair, collection, 'source-to-target'),
    { text: 'Hund', language: 'Niemiecki' },
  );
});

test('falls back to expected translation based on direction when neither language is Polish', () => {
  const pair = { sourceText: 'cat', targetText: 'Katze' };
  const collection = { sourceLanguage: 'English', targetLanguage: 'German' };

  assert.deepEqual(
    selectWordToSpeak(pair, collection, 'source-to-target'),
    { text: 'Katze', language: 'German' },
  );
  assert.deepEqual(
    selectWordToSpeak(pair, collection, 'target-to-source'),
    { text: 'cat', language: 'English' },
  );
});

test('uses per-pair languages in mixed problematic practice collections', () => {
  const mixedCollection = { sourceLanguage: 'Mixed', targetLanguage: 'Mixed' };

  assert.deepEqual(
    selectWordToSpeak(
      { sourceText: 'cat', targetText: 'kot', sourceLanguage: 'Angielski', targetLanguage: 'Polski' },
      mixedCollection,
      'source-to-target',
    ),
    { text: 'cat', language: 'Angielski' },
  );

  assert.deepEqual(
    selectWordToSpeak(
      { sourceText: 'pies', targetText: 'dog', sourceLanguage: 'Polski', targetLanguage: 'Angielski' },
      mixedCollection,
      'target-to-source',
    ),
    { text: 'dog', language: 'Angielski' },
  );
});
