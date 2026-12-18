using System;
using System.IO;
using System.Text;
using System.Text.Json;
using System.Threading.Tasks;
using System.Collections.Generic;
using Microsoft.AspNetCore.Hosting;
using Moq;
using NUnit.Framework;
using OPAOWebService.Server.Business;
using OPAOWebService.Server.Models.DTOs;

namespace OPAOWebService.Tests.Business
{
    [TestFixture]
    public class LogServiceTests
    {
        private Mock<IWebHostEnvironment> _envMock;
        private string _sandboxPath;
        private string _logsDirectory;

        [SetUp]
        public void SetUp()
        {
            _envMock = new Mock<IWebHostEnvironment>(MockBehavior.Strict);

            // Create an isolated, safe local filesystem sandbox for file IO tracking
            _sandboxPath = Path.Combine(TestContext.CurrentContext.TestDirectory, "Sandbox_" + Guid.NewGuid().ToString("N"));
            _logsDirectory = Path.Combine(_sandboxPath, "logs");

            _envMock.Setup(e => e.ContentRootPath).Returns(_sandboxPath);
        }

        [TearDown]
        public void TearDown()
        {
            // Wipe out the test sandbox folder and all nested testing fragments safely
            if (Directory.Exists(_sandboxPath))
            {
                Directory.Delete(_sandboxPath, true);
            }
        }

        private LogService CreateSut() => new LogService(_envMock.Object);

        private void EnsureLogsDirectoryExists() => Directory.CreateDirectory(_logsDirectory);

        private void WriteLogFile(string fileName, string content)
        {
            EnsureLogsDirectoryExists();
            File.WriteAllText(Path.Combine(_logsDirectory, fileName), content, Encoding.UTF8);
        }

        #region Happy Path Tests (7 Tests)

        [Test]
        [Category("HappyPath")]
        public async Task Test1_GetApiLogsAsync_ReturnsEmptyList_WhenLogsDirectoryDoesNotExist()
        {
            // Arrange
            var sut = CreateSut();

            // Act
            var result = await sut.GetApiLogsAsync();

            // Assert
            Assert.That(result, Is.Not.Null);
            Assert.That(result, Is.Empty);
        }

        [Test]
        [Category("HappyPath")]
        public async Task Test2_GetApiLogsAsync_ReturnsEmptyList_WhenLogsDirectoryIsEmpty()
        {
            // Arrange
            EnsureLogsDirectoryExists();
            var sut = CreateSut();

            // Act
            var result = await sut.GetApiLogsAsync();

            // Assert
            Assert.That(result, Is.Empty);
        }

        [Test]
        [Category("HappyPath")]
        public async Task Test3_GetApiLogsAsync_ParsesSingleValidLogEntrySuccessfully()
        {
            // Arrange
            var entry = new LogEntry { Datetime = DateTimeOffset.Now, Description = "Information trace log message." };
            string rawJsonLine = JsonSerializer.Serialize(entry);
            WriteLogFile("api-logs-20260611.json", rawJsonLine);

            var sut = CreateSut();

            // Act
            var result = await sut.GetApiLogsAsync();

            // Assert
            Assert.Multiple(() =>
            {
                Assert.That(result, Has.Count.EqualTo(1));
                Assert.That(result[0].Description, Is.EqualTo(entry.Description));
            });
        }

        [Test]
        [Category("HappyPath")]
        public async Task Test4_GetApiLogsAsync_ParsesMultipleValidLinesFromSingleFile()
        {
            // Arrange
            var sb = new StringBuilder();
            sb.AppendLine(JsonSerializer.Serialize(new LogEntry { Datetime = DateTimeOffset.Now.AddMinutes(-5), Description = "First" }));
            sb.AppendLine(JsonSerializer.Serialize(new LogEntry { Datetime = DateTimeOffset.Now, Description = "Second" }));

            WriteLogFile("api-logs-20260611.json", sb.ToString());
            var sut = CreateSut();

            // Act
            var result = await sut.GetApiLogsAsync();

            // Assert
            Assert.That(result, Has.Count.EqualTo(2));
        }

        [Test]
        [Category("HappyPath")]
        public async Task Test5_GetApiLogsAsync_AggregatesLogsFromMultipleMatchingFiles()
        {
            // Arrange
            WriteLogFile("api-logs-20260610.json", JsonSerializer.Serialize(new LogEntry { Datetime = DateTimeOffset.Now.AddDays(-1), Description = "Day 1" }));
            WriteLogFile("api-logs-20260611.json", JsonSerializer.Serialize(new LogEntry { Datetime = DateTimeOffset.Now, Description = "Day 2" }));

            var sut = CreateSut();

            // Act
            var result = await sut.GetApiLogsAsync();

            // Assert
            Assert.That(result, Has.Count.EqualTo(2));
        }

        [Test]
        [Category("HappyPath")]
        public async Task Test6_GetApiLogsAsync_SortsEntriesByDateDescending_NewestFirst()
        {
            // Arrange
            var olderDate = new DateTimeOffset(2026, 6, 10, 10, 0, 0, TimeSpan.Zero);
            var newerDate = new DateTimeOffset(2026, 6, 11, 14, 0, 0, TimeSpan.Zero);

            var sb = new StringBuilder();
            sb.AppendLine(JsonSerializer.Serialize(new LogEntry { Datetime = olderDate, Description = "Older" }));
            sb.AppendLine(JsonSerializer.Serialize(new LogEntry { Datetime = newerDate, Description = "Newer" }));

            WriteLogFile("api-logs-combined.json", sb.ToString());
            var sut = CreateSut();

            // Act
            var result = await sut.GetApiLogsAsync();

            // Assert
            Assert.Multiple(() =>
            {
                Assert.That(result[0].Datetime, Is.EqualTo(newerDate));
                Assert.That(result[1].Datetime, Is.EqualTo(olderDate));
            });
        }

        [Test]
        [Category("HappyPath")]
        public async Task Test7_GetApiLogsAsync_HandlesPropertyNameCaseInsensitivityCorrectly()
        {
            // Arrange
            string lowercaseJson = "{\"datetime\":\"2026-06-11T12:00:00+00:00\",\"description\":\"Case insensitive check\"}";
            WriteLogFile("api-logs-case.json", lowercaseJson);

            var sut = CreateSut();

            // Act
            var result = await sut.GetApiLogsAsync();

            // Assert
            Assert.Multiple(() =>
            {
                Assert.That(result, Has.Count.EqualTo(1));
                Assert.That(result[0].Description, Is.EqualTo("Case insensitive check"));
            });
        }

        #endregion

        #region Edge Case Tests (7 Tests)

        [Test]
        [Category("EdgeCase")]
        public async Task Test8_GetApiLogsAsync_IgnoresFilesNotMatchingPatternPrefix()
        {
            // Arrange
            WriteLogFile("error-logs-20260611.json", JsonSerializer.Serialize(new LogEntry { Datetime = DateTimeOffset.Now, Description = "Ignored" }));
            WriteLogFile("api-logs-20260611.json", JsonSerializer.Serialize(new LogEntry { Datetime = DateTimeOffset.Now, Description = "Tracked" }));

            var sut = CreateSut();

            // Act
            var result = await sut.GetApiLogsAsync();

            // Assert
            Assert.Multiple(() =>
            {
                Assert.That(result, Has.Count.EqualTo(1));
                Assert.That(result[0].Description, Is.EqualTo("Tracked"));
            });
        }

        [Test]
        [Category("EdgeCase")]
        public async Task Test9_GetApiLogsAsync_SkipsEmptyLinesWithoutThrowingExceptions()
        {
            // Arrange
            var sb = new StringBuilder();
            sb.AppendLine(JsonSerializer.Serialize(new LogEntry { Datetime = DateTimeOffset.Now, Description = "Valid Line" }));
            sb.AppendLine(""); // Empty entry line
            sb.AppendLine("   "); // Whitespace entry line

            WriteLogFile("api-logs-whitespace.json", sb.ToString());
            var sut = CreateSut();

            // Act
            var result = await sut.GetApiLogsAsync();

            // Assert
            Assert.That(result, Has.Count.EqualTo(1));
        }

        [Test]
        [Category("EdgeCase")]
        public async Task Test10_GetApiLogsAsync_SkipsMalformedJsonLinesGracefully()
        {
            // Arrange
            var sb = new StringBuilder();
            sb.AppendLine("{ broken json fragment... }");
            sb.AppendLine(JsonSerializer.Serialize(new LogEntry { Datetime = DateTimeOffset.Now, Description = "Valid Line After Malformed" }));

            WriteLogFile("api-logs-corrupt.json", sb.ToString());
            var sut = CreateSut();

            // Act
            var result = await sut.GetApiLogsAsync();

            // Assert
            Assert.Multiple(() =>
            {
                Assert.That(result, Has.Count.EqualTo(1));
                Assert.That(result[0].Description, Is.EqualTo("Valid Line After Malformed"));
            });
        }

        [Test]
        [Category("EdgeCase")]
        public async Task Test11_GetApiLogsAsync_HandlesLinesThatDeserializeToNullObject()
        {
            // Arrange
            WriteLogFile("api-logs-null-value.json", "null");
            var sut = CreateSut();

            // Act
            var result = await sut.GetApiLogsAsync();

            // Assert
            Assert.That(result, Is.Empty);
        }

        [Test]
        [Category("EdgeCase")]
        public async Task Test12_GetApiLogsAsync_ProcessesExtraneousJsonFieldsSuccessfully()
        {
            // Arrange
            string customJson = "{\"Datetime\":\"2026-06-11T12:00:00+00:00\",\"Description\":\"OK\",\"UnknownProperty\":\"IgnoreMe\"}";
            WriteLogFile("api-logs-extended.json", customJson);

            var sut = CreateSut();

            // Act
            var result = await sut.GetApiLogsAsync();

            // Assert
            Assert.That(result, Has.Count.EqualTo(1));
        }
            
        [Test]
        [Category("EdgeCase")]
        public async Task Test13_GetApiLogsAsync_HandlesLogsWithIdenticalTimestampsCorrectly()
        {
            // Arrange
            var commonTime = new DateTimeOffset(2026, 6, 11, 12, 0, 0, TimeSpan.Zero);
            var sb = new StringBuilder();sb.AppendLine(JsonSerializer.Serialize(new LogEntry { Datetime = commonTime, Description = "Event A" }));
            sb.AppendLine(JsonSerializer.Serialize(new LogEntry { Datetime = commonTime, Description = "Event B" }));
            WriteLogFile("api-logs-matching-time.json", sb.ToString());var sut = CreateSut();
            
            // Act
            var result = await sut.GetApiLogsAsync();
            
            // Assert
            //
            Assert.That(result, Has.Count.EqualTo(2));
        
        }
        [Test]
        [Category("EdgeCase")]
        public async Task Test14_GetApiLogsAsync_WorksWhenLogFilesHaveVaryingDateFormatsInName()
        {
            // Arrange
            WriteLogFile("api-logs-v1.json", JsonSerializer.Serialize(new LogEntry { Datetime = DateTimeOffset.Now, Description = "Logged" }));
            WriteLogFile("api-logs-2026.json", JsonSerializer.Serialize(new LogEntry { Datetime = DateTimeOffset.Now, Description = "Logged Too" }));
            var sut = CreateSut();
            
            // Act
            var result = await sut.GetApiLogsAsync();
            
            // Assert
            Assert.That(result, Has.Count.EqualTo(2));
        }
        #endregion

        #region Exception Case Tests (7 Tests)
        [Test]
        [Category("ExceptionCase")]
        public void Test15_Constructor_ThrowsNullReferenceException_WhenWebHostEnvironmentIsNull()
        {
            // Act & Assert
            Assert.Throws<NullReferenceException>(() =>
            {
                _ = new LogService(null!);
            });
        }

        [Test]
        [Category("ExceptionCase")]
        public async Task Test16_GetApiLogsAsync_HandlesConcurrentReadWriteFileShareStreams()
        {
            // Arrange
            string filePath = Path.Combine(_logsDirectory, "api-logs-shared.json");EnsureLogsDirectoryExists();
            
            // Open a dynamic write stream simulating Serilog locking the file actively
            //
            using var activeWriter = new FileStream(filePath, FileMode.Create, FileAccess.Write, FileShare.ReadWrite);
            
            byte[] logBytes = Encoding.UTF8.GetBytes(JsonSerializer.Serialize(new LogEntry { Datetime = DateTimeOffset.Now, Description = "Active Locked Stream Event" }) + Environment.NewLine);await activeWriter.WriteAsync(logBytes, 0, logBytes.Length);await activeWriter.FlushAsync();
            
            var sut = CreateSut();
            
            // Act & Assert
            Assert.DoesNotThrowAsync(async () =>{var result = await sut.GetApiLogsAsync();
            Assert.That(result, Has.Count.EqualTo(1));});
        }
        
        [Test]
        [Category("ExceptionCase")]
        public void Test17_GetApiLogsAsync_DoesNotThrow_IfRootDirectoryAccessIsRevoked()
        {
            //Arrange_envMock.Setup(e => e.ContentRootPath).Returns("Z:\InvalidVol\NonExistentFolder\");
          
            var sut = CreateSut();
            // Act & Assert
            Assert.DoesNotThrowAsync(async () =>{var logs = await sut.GetApiLogsAsync();
                
            Assert.That(logs, Is.Empty);});}
        
        [Test]
        [Category("ExceptionCase")]
        
        public async Task Test18_GetApiLogsAsync_CatchesInvalidJsonValueDataTypesWithoutCrashing()
        {
            
            // Arrange
            string invalidTypeJson = "{'Datetime': true, 'Description': 12345}";
            WriteLogFile("api-logs-type-mismatch.json", invalidTypeJson);
            var sut = CreateSut();
            
            // Act
            var result = await sut.GetApiLogsAsync();
            
            // Assert
            Assert.That(result, Is.Empty);
        }
        [Test]
        [Category("ExceptionCase")]
        public async Task Test19_GetApiLogsAsync_HandlesUnmappableCharactersGracefully()
        {
            // Arrange
            byte[] corruptBytes = { 0x7B, 0x22, 0xFF, 0xFE, 0x7D };
            EnsureLogsDirectoryExists();
            File.WriteAllBytes(Path.Combine(_logsDirectory, "api-logs-binary.json"), corruptBytes);
            
            var sut = CreateSut();
            
            // Act
            var result = await sut.GetApiLogsAsync();
            
            // Assert
            Assert.That(result, Is.Empty);
        }
        [Test]
        [Category("ExceptionCase")]
        public async Task Test20_GetApiLogsAsync_GracefullyHandlesPartialFileTruncation()
        {
            // Arrange
            string truncatedLine = "{'Datetime':'2026-06-11T12:00:00+00:00','Description':'Half Written' }";
            WriteLogFile("api-logs-truncated.json", truncatedLine);
            var sut = CreateSut();
            
            // Act
            var result = await sut.GetApiLogsAsync();
            
            // Assert
            Assert.That(result, Is.Empty);
        }[Test]
        [Category("ExceptionCase")]
        public async Task Test21_GetApiLogsAsync_MaintainsIntegrityWhenFileIsEmpty()
        {
            // Arrange
            WriteLogFile("api-logs-empty.json", "");
            var sut = CreateSut();
            
            // Act
            
            var result = await sut.GetApiLogsAsync();
            
            // Assert
            Assert.That(result, Is.Empty);
        }
        #endregion
    }
                                                                                             
}