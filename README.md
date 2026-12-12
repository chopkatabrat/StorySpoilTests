# StorySpoil API Tests

NUnit + RestSharp automated API tests for the SoftUni Back-End Test Automation exam.

## Requirements

- .NET 8 SDK
- Visual Studio 2022 (or another .NET-compatible IDE)
- A valid Story Spoiler account

## Configure credentials (PowerShell)

Open a terminal in the solution folder and set your account credentials:

```powershell
$env:STORY_USERNAME = "your_username"
$env:STORY_PASSWORD = "your_password"
```

Do not commit real credentials to GitHub or include them in the ZIP archive.

## Run locally

```powershell
dotnet restore StorySpoilTests.sln
dotnet build StorySpoilTests.sln
dotnet test StorySpoilTests.sln
```

The tests authenticate once, then run in the required order. The create test stores the generated StoryId for the edit and delete tests.

## GitHub Actions

The workflow is located at `.github/workflows/ci.yml` and runs on pushes to `main`.

In GitHub, open **Settings → Secrets and variables → Actions → New repository secret** and add:

- `STORY_USERNAME`
- `STORY_PASSWORD`

Push the project to the public `main` branch. The workflow will restore, build, and run the tests.

## Important API availability note

The exam document specifies the API at `http://144.91.123.158:100/api`. The API must be reachable for the integration tests to pass. If the exam server is offline, the tests cannot complete successfully even if the project builds correctly.
