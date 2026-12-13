# Farbound

An independent expansion for **Kerbal Space Program 1.12.5**. Start with a crewed industrial lander, establish a surface outpost, fly a supply route, and use the materials to build your next vessel in orbit. Two new star systems give that infrastructure a destination.

**Development preview.** Implementation and integration testing are in progress. The source checkout requires a build. Keep a separate test install and save.

- [Project goal and acceptance checks](docs/Goal.md)
- [KSP 2 feature research and sources](docs/Promises.md)

## Compile from source

Use Python 3 and the .NET 10 SDK. Run `python3 tools/references.py` to verify and extract the [KSP reference assemblies](https://github.com/KSPModdingLibs/KSPLibs), then `dotnet build Farbound.csproj -c Release`. Alternatively, pass `-p:KspManaged="/path/to/Managed"` to build with your own KSP 1.12.5 managed assemblies.

Farbound is a community project. It is unaffiliated with the developers and publishers of Kerbal Space Program.
