// Must fail in both runners, by timeout.
it('CANARY test that never settles', () => new Promise(() => {}));
