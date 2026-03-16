# AlphaPTS.Tests - Unit Test Project

## Overview

Test projesi, AlphaPTS uygulamasının kritik servislerini test etmek için xUnit framework'ü kullanır.

## Running Tests

```bash
# Tüm testleri çalıştır
dotnet test

# Spesifik test sınıfını çalıştır
dotnet test --filter "ClassName"

# Verbose çıktı
dotnet test -v normal

# Watch mode (dosya değişince otomatik çalıştır)
dotnet watch test
```

## Test Structure

```
AlphaPTS.Tests/
├── UIStateManagerTests.cs         # UI state management tests
├── PlateEventServiceTests.cs      # Plate event handling tests
└── CameraStreamingServiceTests.cs # Camera streaming tests
```

## Test Categories

### UIStateManagerTests (13 tests)
- Fullscreen mode toggle/enter/exit
- Panel visibility management
- Signal indicator colors
- Status updates
- Flash effects

### PlateEventServiceTests (9 tests)
- Duplicate plate detection
- Cache management
- Event processing

### CameraStreamingServiceTests (5 tests)
- Constructor validation
- Camera loading
- Stream management

## Mocking

Tests use Moq framework for mocking interfaces:

```csharp
var mockLogger = new Mock<ILogger>();
var service = new PlateEventService(repo, mockLogger.Object);
```

## Important Notes

1. **No Database Access**: Tests use stub implementations instead of real repositories
2. **No External Dependencies**: Tests are isolated and don't require network/file access
3. **Fast Execution**: All tests run in ~2 seconds

## Adding New Tests

1. Create a new test class in a `[ServiceName]Tests.cs` file
2. Use xUnit `[Fact]` attribute for individual tests
3. Follow AAA pattern: Arrange, Act, Assert
4. Use descriptive test names following: `Method_Scenario_ExpectedResult`

Example:
```csharp
[Fact]
public void IsDuplicatePlate_WithinTimeout_ReturnsTrue()
{
    // Arrange
    var service = new PlateEventService(new TestPlateRepository());
    service.IsDuplicatePlate("ABC123", "Entry", 5, 10);
    
    // Act
    var result = service.IsDuplicatePlate("ABC123", "Entry", 5, 10);
    
    // Assert
    Assert.True(result);
}
```

## Debugging Tests

To debug a specific test in Visual Studio:
1. Right-click on the test method
2. Select "Debug Tests"
3. Or set breakpoints and use Test Explorer

## CI/CD Integration

These tests are designed to run in CI/CD pipelines:

```yaml
# Example Azure Pipelines
- task: DotNetCoreCLI@2
  inputs:
    command: 'test'
    projects: 'AlphaPTS.Tests/AlphaPTS.Tests.csproj'
    arguments: '--logger trx'
```

## Coverage

Current test coverage:
- **UIStateManager**: 100% method coverage
- **PlateEventService**: 75% method coverage (cache operations)
- **CameraStreamingService**: 40% method coverage (requires refactoring for better mockability)

## Future Improvements

1. Extract interfaces from repositories for better mocking
2. Add integration tests
3. Add performance benchmarks
4. Add UI automation tests
