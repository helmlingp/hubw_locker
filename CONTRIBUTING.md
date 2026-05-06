# Contributing to hubw_locker

Thank you for your interest in contributing to `hubw_locker`.

## Table of Contents

- [Code of Conduct](#code-of-conduct)
- [Getting Started](#getting-started)
- [Development Setup](#development-setup)
- [Testing](#testing)
- [How to Contribute](#how-to-contribute)
- [Commit messages](#commit-messages)
- [Pull Request Process](#pull-request-process)
- [Project Structure](#project-structure)
- [Security notes](#security-notes)

## Code of Conduct

Please be respectful, constructive, and professional in all project interactions.

- Assume positive intent
- Keep feedback specific and actionable
- Focus discussions on the code and behavior, not individuals

## Getting Started

### Prerequisites

- Windows 10/11
- .NET 10.0 SDK
- Visual Studio 2022 or VS Code with C# Dev Kit
- Git

### Fork and Clone

1. Fork the repository
2. Clone your fork:
   ```bash
   git clone https://github.com/YOUR_USERNAME/hubw_locker.git
   cd hubw_locker
   ```
3. Add upstream remote:
   ```bash
   git remote add upstream https://github.com/helmlingp/hubw_locker.git
   ```

## Development Setup

### 1. Install Dependencies

```bash
dotnet restore
```

### 2. Build the Project

```bash
dotnet build
```

### 3. Run in Development Mode

Open in Visual Studio 2022:
- Open `hubw_locker.sln`
- Press F5 to build and run with debugger

Or use VS Code:
- Open the project folder
- Press F5 (Run and Debug)

### 4. Watch for Changes (Optional)

```bash
dotnet watch run
```

### 5. Configuration-related changes

If changing config-driven behavior, update:

- `LocalSettings.json`
- `Templates/LocalSettings.template.json`
- Any impacted docs (`README.md`, `DEPLOYMENT.md`, `CHANGELOG.md`)

## Testing

Before opening a PR:

- [ ] `dotnet build` succeeds
- [ ] Changed mode(s) run correctly
- [ ] UI changes checked in relevant pages (lock/offline/out-of-compliance)
- [ ] Token replacement and settings behavior verified when applicable
- [ ] No unintended changes in generated/output folders

## How to Contribute

### Reporting Bugs

Before creating bug reports, please check existing issues. When creating a bug report, include:

- **Description**: Clear description of the issue
- **Steps to Reproduce**: Detailed steps to reproduce the behavior
- **Expected Behavior**: What you expected to happen
- **Actual Behavior**: What actually happened
- **Environment**: 
  - OS version
  - .NET version
  - Application version
- **Screenshots**: If applicable
- **Logs**: Any error messages or debug output

### Suggesting Enhancements

Enhancement suggestions are tracked as GitHub issues. When creating an enhancement suggestion, include:

- **Clear title and description**
- **Use case**: Why this enhancement would be useful
- **Proposed solution**: How you envision this working
- **Alternatives considered**: Other solutions you've thought about
- **Additional context**: Screenshots, mockups, etc.

### Code Contributions

1. **Check existing issues** or create one to discuss your proposed changes
2. **Create a feature branch** from `main`:
   ```bash
   git checkout -b feature/your-feature-name
   ```
3. **Make your changes** following the coding standards
4. **Test your changes** thoroughly
5. **Commit your changes** with clear commit messages
6. **Push to your fork**:
   ```bash
   git push origin feature/your-feature-name
   ```
7. **Create a Pull Request**

## Commit messages

Prefer conventional prefixes:

- `feat:` new functionality
- `fix:` bug fix
- `docs:` documentation updates
- `refactor:` internal cleanup
- `chore:` maintenance

Examples:

- `fix(lock): load lock copy from LocalSettings LockOptions`
- `feat(branding): support logo override from exe directory`
- `docs: update contributing and deployment guides`

## Pull Request Process

### Before Submitting

1. **Update documentation** if needed
2. **Test thoroughly** on Windows 10 and 11
3. **Update README.md** with any new features
4. **Check code style** compliance
5. **Verify no merge conflicts** with main branch

### PR description should include

- What changed
- Why the change was needed
- Config/deployment impact
- Screenshots for UI changes

### PR Description Template

```markdown
## Description
Brief description of changes

## Type of Change
- [ ] Bug fix (non-breaking change fixing an issue)
- [ ] New feature (non-breaking change adding functionality)
- [ ] Breaking change (fix or feature causing existing functionality to not work as expected)
- [ ] Documentation update

## Testing
Describe testing performed:
- Test scenario 1
- Test scenario 2

## Checklist
- [ ] Code follows project style guidelines
- [ ] Self-review performed
- [ ] Comments added for complex code
- [ ] Documentation updated
- [ ] No new warnings generated
- [ ] Manual testing completed

## Screenshots (if applicable)
Add screenshots of UI changes

## Related Issues
Fixes #(issue number)
```

### Review Process

1. Maintainers will review your PR
2. Address any requested changes
3. Once approved, your PR will be merged
4. Your contribution will be credited

### After Merge

1. Pull the latest main branch:
   ```bash
   git checkout main
   git pull upstream main
   ```
2. Delete your feature branch:
   ```bash
   git branch -d feature/your-feature-name
   ```

## Project Structure

```text
hubw_locker/
├── Assets/                      # Images, Lottie JSON, static resources
├── Models/                      # Strongly typed config/workflow models
├── Services/                    # Configuration, remediation, scheduler, unlock services
├── Styles/                      # Shared XAML styles
├── ViewModels/                  # MVVM view models and commands
├── Views/                       # XAML pages and code-behind
├── Tests/                       # Test/support scripts and sample settings
├── LocalSettings.json           # Runtime baseline configuration
├── Templates/                   # Deployment/config templates
├── MainWindow.xaml(.cs)         # App shell and mode routing
└── hubw_locker.csproj           # Build/project metadata
```

### Security notes

- Never commit secrets/credentials
- Keep `AdminOptions:PinHash` hashed (no plaintext PIN)
- `LockOptions:UnlockSeed` is fallback-only; certificate path is preferred
