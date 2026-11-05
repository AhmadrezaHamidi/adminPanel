# OmidBank.Common.Local (DEV ONLY)

A local replacement for the private package `OmidBank.Common` 14.4.4. It exists only so Identity can be built on a machine that cannot reach `nuget.abromid.ir`.

- **Never publish or push this package to any feed.** It is not the real package. Third-party clients in it are `DEV STUB`s that return a failure or neutral result.
- Do not change `identityservice/custom-nuget/NuGet.Config`. This folder has its own `NuGet.Local.config`.

## Use

```powershell
.\tools\OmidBank.Common.Local\Build-LocalPackage.ps1      # packs to %USERPROFILE%\.nuget\local-omidbank
dotnet restore identityservice\IdentityService.sln --configfile tools\OmidBank.Common.Local\NuGet.Local.config
dotnet build identityservice\IdentityService.sln --no-restore
```

## Remove (before using the real package)

```powershell
Remove-Item -Recurse -Force "$env:USERPROFILE\.nuget\packages\omidbank.common\14.4.4"
Remove-Item -Recurse -Force "$env:USERPROFILE\.nuget\local-omidbank"
```

If you skip this, NuGet keeps using the cached stub, because it has the same id and version as the real package.
