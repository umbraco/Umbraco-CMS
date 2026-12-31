import {expect, Locator, Page} from "@playwright/test";
import {ConstantHelper} from "./ConstantHelper";
import {StylesheetUiHelper} from "./StylesheetUiHelper";
import {umbracoConfig} from "../umbraco.config";
import {PartialViewUiHelper} from "./PartialViewUiHelper";
import {ScriptUiHelper} from "./ScriptUiHelper";
import {TemplateUiHelper} from "./TemplateUiHelper";
import {LoginUiHelper} from "./LoginUiHelper";
import {LogViewerUiHelper} from "./LogViewerUiHelper";
import {TelemetryDataUiHelper} from "./TelemetryDataUiHelper";
import {DataTypeUiHelper} from "./DataTypeUiHelper";
import {RelationTypeUiHelper} from "./RelationTypeUiHelper";
import {PackageUiHelper} from "./PackageUiHelper";
import {LanguageUiHelper} from "./LanguageUiHelper";
import {ModelsBuilderUiHelper} from "./ModelsBuilderUiHelper";
import {PublishedStatusUiHelper} from "./PublishedStatusUiHelper";
import {HealthCheckUiHelper} from "./HealthCheckUiHelper";
import {ProfilingUiHelper} from "./ProfilingUiHelper";
import {WelcomeDashboardUiHelper} from './WelcomeDashboardUiHelper';
import {ContentUiHelper} from "./ContentUiHelper";
import {DocumentTypeUiHelper} from "./DocumentTypeUiHelper";
import {RedirectManagementUiHelper} from './RedirectManagementUiHelper';
import {MemberGroupUiHelper} from "./MemberGroupUiHelper";
import {MemberUiHelper} from "./MemberUiHelper";
import {MemberTypeUiHelper} from "./MemberTypeUiHelper";
import {MemberAuthenticationUiHelper} from "./MemberAuthenticationUiHelper";
import {MediaTypeUiHelper} from "./MediaTypeUiHelper";
import {UserUiHelper} from "./UserUiHelper";
import {UserGroupUiHelper} from "./UserGroupUiHelper";
import {MediaUiHelper} from "./MediaUiHelper";
import {DocumentBlueprintUiHelper} from "./DocumentBlueprintUiHelper";
import {DictionaryUiHelper} from "./DictionaryUiHelper";
import {ContentRenderUiHelper} from './ContentRenderUiHelper';
import {FormsUiHelper} from "./FormsUiHelper";
import {CurrentUserProfileUiHelper} from './CurrentUserProfileUiHelper';
import {WebhookUiHelper} from "./WebhookUiHelper";
import {InstallUiHelper} from "./differentAppSettingsHelpers/InstallUiHelper";
import {ExternalLoginUiHelpers} from "./differentAppSettingsHelpers/ExternalLoginUiHelpers";
import {LibraryUiHelper} from "./LibraryUiHelper";
import {PreviewUiHelper} from "./PreviewUiHelper";
import {BackofficeSearchUiHelper} from "./BackofficeSearchUiHelper";
import {SearchManagementUiHelper} from './SearchManagementUiHelper';

export class UiHelpers {
  page: Page;
  stylesheet: StylesheetUiHelper;
  partialView: PartialViewUiHelper;
  dictionary: DictionaryUiHelper;
  script: ScriptUiHelper;
  template: TemplateUiHelper;
  login: LoginUiHelper;
  logViewer: LogViewerUiHelper;
  telemetryData: TelemetryDataUiHelper;
  dataType: DataTypeUiHelper;
  relationType: RelationTypeUiHelper;
  package: PackageUiHelper;
  language: LanguageUiHelper;
  modelsBuilder: ModelsBuilderUiHelper;
  publishedStatus: PublishedStatusUiHelper;
  healthCheck: HealthCheckUiHelper;
  profiling: ProfilingUiHelper;
  welcomeDashboard: WelcomeDashboardUiHelper;
  content: ContentUiHelper;
  documentType: DocumentTypeUiHelper;
  redirectManagement: RedirectManagementUiHelper;
  memberGroup: MemberGroupUiHelper;
  member: MemberUiHelper;
  memberType: MemberTypeUiHelper;
  memberAuthentication: MemberAuthenticationUiHelper;
  mediaType: MediaTypeUiHelper;
  user: UserUiHelper;
  userGroup: UserGroupUiHelper;
  media: MediaUiHelper;
  documentBlueprint: DocumentBlueprintUiHelper;
  contentRender: ContentRenderUiHelper;
  form: FormsUiHelper;
  currentUserProfile: CurrentUserProfileUiHelper;
  webhook: WebhookUiHelper;
  install: InstallUiHelper;
  externalLogin: ExternalLoginUiHelpers;
  library: LibraryUiHelper;
  preview: PreviewUiHelper;
  backofficeSearch: BackofficeSearchUiHelper;
  searchManagement: SearchManagementUiHelper;
  private readonly sectionLinks: Locator;

  constructor(page: Page) {
    this.page = page;
    this.sectionLinks = page.getByTestId('section-links');
    this.stylesheet = new StylesheetUiHelper(this.page);
    this.partialView = new PartialViewUiHelper(this.page);
    this.script = new ScriptUiHelper(this.page);
    this.template = new TemplateUiHelper(this.page);
    this.dictionary = new DictionaryUiHelper(this.page);
    this.login = new LoginUiHelper(this.page);
    this.logViewer = new LogViewerUiHelper(this.page);
    this.telemetryData = new TelemetryDataUiHelper(this.page);
    this.dataType = new DataTypeUiHelper(this.page);
    this.relationType = new RelationTypeUiHelper(this.page);
    this.package = new PackageUiHelper(this.page);
    this.language = new LanguageUiHelper(this.page);
    this.modelsBuilder = new ModelsBuilderUiHelper(this.page);
    this.publishedStatus = new PublishedStatusUiHelper(this.page);
    this.healthCheck = new HealthCheckUiHelper(this.page);
    this.profiling = new ProfilingUiHelper(this.page);
    this.welcomeDashboard = new WelcomeDashboardUiHelper(this.page);
    this.content = new ContentUiHelper(this.page);
    this.documentType = new DocumentTypeUiHelper(this.page);
    this.redirectManagement = new RedirectManagementUiHelper(this.page);
    this.memberGroup = new MemberGroupUiHelper(this.page);
    this.member = new MemberUiHelper(this.page);
    this.memberType = new MemberTypeUiHelper(this.page);
    this.memberAuthentication = new MemberAuthenticationUiHelper(this.page);
    this.mediaType = new MediaTypeUiHelper(this.page);
    this.user = new UserUiHelper(this.page);
    this.userGroup = new UserGroupUiHelper(this.page);
    this.media = new MediaUiHelper(this.page);
    this.documentBlueprint = new DocumentBlueprintUiHelper(this.page);
    this.contentRender = new ContentRenderUiHelper(this.page);
    this.form = new FormsUiHelper(this.page);
    this.currentUserProfile = new CurrentUserProfileUiHelper(this.page);
    this.webhook = new WebhookUiHelper(this.page);
    this.install = new InstallUiHelper(this.page);
    this.externalLogin = new ExternalLoginUiHelpers(this.page);
    this.library = new LibraryUiHelper(this.page);
    this.preview = new PreviewUiHelper(this.page);
    this.backofficeSearch = new BackofficeSearchUiHelper(this.page);
    this.searchManagement = new SearchManagementUiHelper(this.page);
  }

  async goToBackOffice() {
    await this.page.goto(umbracoConfig.environment.baseUrl + '/umbraco');
  }

  // Opens the backoffice the way another site links to it: in a new tab, which a script is allowed to close.
  async goToBackOfficeInNewTab() {
    const backOfficeUrl = umbracoConfig.environment.baseUrl + '/umbraco';
    await this.page.setContent(`<a href="${backOfficeUrl}" target="_blank">Open the backoffice</a>`);
    const [backOfficeTab] = await Promise.all([
      this.page.context().waitForEvent('page'),
      this.page.getByRole('link', {name: 'Open the backoffice'}).click(),
    ]);
    return backOfficeTab;
  }

  async waitForTimeout(timeout: number) {
    await this.page.waitForTimeout(timeout);
  }

  async reloadPage() {
    await this.page.reload();
    await expect(this.sectionLinks).toBeVisible({timeout: ConstantHelper.timeout.navigation});
  }

  async goBackPage() {
    await this.page.goBack();
  }
}