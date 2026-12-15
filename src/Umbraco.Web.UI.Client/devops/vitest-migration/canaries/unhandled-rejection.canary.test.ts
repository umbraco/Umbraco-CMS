// Must fail in both runners: a rejection nobody awaits, raised while the test passes.
it('CANARY unhandled rejection', () => {
	Promise.reject(new Error('canary: nobody awaited this'));
});
