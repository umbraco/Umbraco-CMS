// UMBRACO_INSTANCE_URLS lists one Umbraco instance per Playwright worker (comma-separated), so workers never share data.
const instanceUrls = (process.env.UMBRACO_INSTANCE_URLS ?? "").split(",").map(url => url.trim()).filter(Boolean);
const parallelIndex = Number(process.env.TEST_PARALLEL_INDEX ?? 0);

if (instanceUrls.length > 0 && parallelIndex >= instanceUrls.length) {
  throw new Error(`UMBRACO_INSTANCE_URLS lists ${instanceUrls.length} Umbraco instances, which is fewer than the number of Playwright workers.`);
}

const umbracoConfig = {
  environment: {
    baseUrl: instanceUrls.length > 0
      ? instanceUrls[parallelIndex]
      : process.env.URL || "https://localhost:44339",
    instanceCount: Math.max(instanceUrls.length, 1)
  },
  user: {
    login: process.env.UMBRACO_USER_LOGIN || "nge@umbraco.dk",
    password: process.env.UMBRACO_USER_PASSWORD || "1234567890"
  },
  member: {
    login: process.env.UMBRACO_MEMBER_LOGIN || "member@example.com",
    password: process.env.UMBRACO_MEMBER_PASSWORD || "Umbraco9Rocks!"
  }
};

// Workers running against separate instances each need their own copy of the files tests write to.
const getWorkerFilePath = (filePath: string) =>
  umbracoConfig.environment.instanceCount > 1
    ? filePath.replace(/(\.[^./\\]+)?$/, `.${parallelIndex}$1`)
    : filePath;

export { umbracoConfig, getWorkerFilePath };
