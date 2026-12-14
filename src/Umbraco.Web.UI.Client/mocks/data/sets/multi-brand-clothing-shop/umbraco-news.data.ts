import type { NewsDashboardItemResponseModel } from '@umbraco-cms/backoffice/external/backend-api';

export const data: Array<NewsDashboardItemResponseModel> = [
	{
		priority: 'High',
		header: 'Welcome to the Multi Brand Clothing Shop!',
		body: `
			<p style="margin-bottom: var(--uui-size-space-4);"><strong>Note:</strong> This is a preview of the Umbraco Backoffice with sample data. It is not a real Umbraco instance.</p>
			<p>Two shops, one Umbraco site. See how <strong>Little Ones</strong> and <strong>The Outdoor Shop</strong> share content, products and media.</p>
			<p>Open the Content section to browse the pages, products and articles, or the Media section for the photography.</p>
		`,
		buttonText: 'Read more about Umbraco CMS',
		imageUrl: '',
		imageAltText: '',
		url: 'https://umbraco.com/products/umbraco-cms/',
	},
	{
		priority: 'Medium',
		header: 'Little Ones Clothing Shop',
		body: '<p>Soft, gentle clothing for babies and children, from organic cotton bodysuits to the <b>Newborn Starter Set</b>.</p>',
		imageUrl: '/umbraco/backoffice/assets/mbcs-hero-little-ones.jpg',
		imageAltText: 'A family playing together',
	},
	{
		priority: 'Medium',
		header: 'The Outdoor Shop',
		body: '<p>Everyday clothing built for the trail and the commute. See how the same page types present a very different brand.</p>',
		imageUrl: '/umbraco/backoffice/assets/mbcs-hero-outdoor-shop.jpg',
		imageAltText: 'A person hiking in the mountains',
	},
	{
		priority: 'Medium',
		header: 'Stories from the shop floor',
		body: '<p>Guides on size, fit and care, from <b>How to Measure Your Child for the Right Size</b> to <b>How to Wash Wool Without Shrinking It</b>.</p>',
		imageUrl: '/umbraco/backoffice/assets/mbcs-lo-article-1.jpg',
		imageAltText: 'A small baby foot',
	},
	{
		priority: 'Medium',
		header: 'Ready for summer',
		body: '<p>Bright prints and light fabrics for long days outside, like the <b>Floral Jersey Dress</b> and the <b>Linen Summer Dress</b>.</p>',
		imageUrl: '/umbraco/backoffice/assets/mbcs-lo-product-5.jpg',
		imageAltText: 'A girl in a red dress playing on the beach',
	},
];
