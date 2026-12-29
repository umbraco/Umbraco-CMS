import type { UmbInputCalendarDurationElement } from './input-calendar-duration.element.js';
import type { Meta, StoryObj } from '@storybook/web-components-vite';

import './input-calendar-duration.element.js';

const meta: Meta<UmbInputCalendarDurationElement> = {
	title: 'Generic Components/Inputs/Calendar Duration',
	component: 'umb-input-calendar-duration',
};

export default meta;
type Story = StoryObj<UmbInputCalendarDurationElement>;

export const Docs: Story = {
	args: {
		label: 'Keep within',
		value: 'P1Y6M',
	},
};

export const Readonly: Story = {
	args: {
		...Docs.args,
		readonly: true,
	},
};

export const RequiredAndPositive: Story = {
	args: {
		label: 'Keep within',
		required: true,
		positive: true,
	},
};
