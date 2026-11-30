# vendor

`OmidBank.Common/` is the OmidBank.Common source this service is built against (from `common-develope`).
It is not part of `OmidBank.Order.slnx`; the projects consume it only as the NuGet package in `../nupkgs/`.

The version is `0.0.14-order.1`, unique on purpose, so that no other `OmidBank.Common 0.0.14` from a company
feed or from the local NuGet cache can be picked up instead.

To change Common: edit the source here, bump `<Version>` in `src/OmidBank.Common/OmidBank.Common.csproj`
(for example `0.0.14-order.2`), then from the repository root run

    dotnet pack vendor/OmidBank.Common/src/OmidBank.Common/OmidBank.Common.csproj -c Release -o nupkgs

delete the old file from `nupkgs/`, and update `Version="..."` of every `OmidBank.Common` PackageReference.
