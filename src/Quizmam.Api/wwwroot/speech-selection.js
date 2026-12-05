(function (root, factory) {
  const helpers = factory();

  if (typeof module === 'object' && module.exports) {
    module.exports = helpers;
  } else {
    Object.assign(root, helpers);
  }
})(globalThis, function () {
  function isPolishLanguage(languageName) {
    const normalized = (languageName || '').trim().toLowerCase();
    return normalized === 'pl'
      || normalized.startsWith('pl-')
      || normalized.includes('pol');
  }

  function selectWordToSpeak(wordPair, collection, direction) {
    if (!wordPair) {
      return { text: '', language: '' };
    }

    const sourceLanguage = wordPair.sourceLanguage || collection?.sourceLanguage || '';
    const targetLanguage = wordPair.targetLanguage || collection?.targetLanguage || '';
    const sourceIsPolish = isPolishLanguage(sourceLanguage);
    const targetIsPolish = isPolishLanguage(targetLanguage);

    if (sourceIsPolish && !targetIsPolish) {
      return { text: wordPair.targetText || '', language: targetLanguage };
    }

    if (!sourceIsPolish && targetIsPolish) {
      return { text: wordPair.sourceText || '', language: sourceLanguage };
    }

    const sourceToTarget = direction !== 'target-to-source';
    return sourceToTarget
      ? { text: wordPair.targetText || '', language: targetLanguage }
      : { text: wordPair.sourceText || '', language: sourceLanguage };
  }

  return { isPolishLanguage, selectWordToSpeak };
});
