import './utils/vitest/msw-global.js';
import './web-test-runner.index.js';
import '@umbraco-cms/backoffice/components';
import 'element-internals-polyfill';
import '@umbraco-ui/uui';
import '@umbraco-ui/uui/themes/light.css';
import './src/css/umb-css.css';
import { chai } from 'vitest';
import { chaiA11yAxe } from 'chai-a11y-axe';
import { chaiDomDiff } from '@open-wc/semantic-dom-diff';
import type { UmbTestRunnerWindow } from '@umbraco-cms/internal/test-utils';

declare const __UMB_TEST_RUN_A11Y__: boolean;

// TODO: remove with Web Test Runner, together with utils/vitest/mocha-hooks.d.ts; keeps Mocha's hook names working meanwhile.
Object.assign(globalThis, { before: beforeAll, after: afterAll });

chai.use(chaiDomDiff);
chai.use(chaiA11yAxe);

(window as UmbTestRunnerWindow).__UMBRACO_TEST_RUN_A11Y_TEST = __UMB_TEST_RUN_A11Y__;

// The router resolves paths against the document base; without one it follows whatever URL a test pushes.
const base = document.createElement('base');
base.href = '/';
document.head.prepend(base);
