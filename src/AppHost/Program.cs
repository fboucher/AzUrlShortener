
using Microsoft.Extensions.Hosting;

var builder = DistributedApplication.CreateBuilder(args);

var customDomain = builder.AddParameter("CustomDomain");
var defaultRedirectUrl = builder.AddParameter("DefaultRedirectUrl");
var nonVanityCodeLength = builder.AddParameter("NonVanityCodeLength");

// To use an existing storage account, you can provide the name and resource group of the existing storage account.
// var existingStorageName = builder.AddParameter("existingStorageName");
// var existingStorageResourceGroup = builder.AddParameter("existingStorageResourceGroup");

var urlStorage = builder.AddAzureStorage("url-data");
					// .AsExisting(existingStorageName, existingStorageResourceGroup);

if (builder.Environment.IsDevelopment())
{
    urlStorage.RunAsEmulator();
}



var strTables = urlStorage.AddTables("strTables");

var azFuncLight = builder.AddAzureFunctionsProject("azfunc-light", "../FunctionsLight/Cloud5mins.ShortenerTools.FunctionsLight.csproj")
							.WithReference(strTables)
							.WaitFor(strTables)
							.WithEnvironment("DefaultRedirectUrl",defaultRedirectUrl)
							.WithExternalHttpEndpoints();

var manAPI = builder.AddDotnetProject("api", "../Api/Cloud5mins.ShortenerTools.Api.csproj")
						.WithReference(strTables)
						.WaitFor(strTables)
						.WithEnvironment("CustomDomain",customDomain)
						.WithEnvironment("DefaultRedirectUrl",defaultRedirectUrl)
						.WithEnvironment("NonVanityCodeLength",nonVanityCodeLength);
						//.WithExternalHttpEndpoints(); // If you want to access the API directly

var admin = builder.AddDotnetProject("admin", "../TinyBlazorAdmin/Cloud5mins.ShortenerTools.TinyBlazorAdmin.csproj")
		.WithExternalHttpEndpoints()
		.WithReference(manAPI);

var appVersion = builder.Configuration["APP_VERSION"];
if (!string.IsNullOrWhiteSpace(appVersion))
{
	admin.WithEnvironment("APP_VERSION", appVersion);
}

builder.Build().Run();
