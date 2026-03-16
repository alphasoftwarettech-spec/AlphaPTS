using System;
using System.Drawing;
using System.Windows.Forms;
using Xunit;
using Moq;
using AlphaPTS.UI.Services;
using AlphaPTS.Core.Interfaces;

namespace AlphaPTS.Tests
{
    public class UIStateManagerTests
    {
        private readonly Mock<ILogger> _mockLogger;
        private Form _testForm;
        private UIStateManager _manager;

        public UIStateManagerTests()
        {
            _mockLogger = new Mock<ILogger>();
            _testForm = new Form();
            _manager = new UIStateManager(_testForm, _mockLogger.Object);
        }

        [Fact]
        public void Constructor_ValidForm_InitializesSuccessfully()
        {
            // Act & Assert
            Assert.NotNull(_manager);
            Assert.False(_manager.IsFullscreen);
        }

        [Fact]
        public void Constructor_NullForm_ThrowsArgumentNullException()
        {
            // Act & Assert
            Assert.Throws<ArgumentNullException>(() => new UIStateManager(null, _mockLogger.Object));
        }

        [Fact]
        public void EnterFullscreen_ValidControl_EntersFullscreen()
        {
            // Arrange
            var pictureBox = new PictureBox();
            var container = new Panel();
            container.Controls.Add(pictureBox);

            bool eventRaised = false;
            _manager.OnFullscreenChanged += (s, isFullscreen) => 
            {
                eventRaised = isFullscreen;
            };

            // Act
            _manager.EnterFullscreen(pictureBox);

            // Assert
            Assert.True(_manager.IsFullscreen);
            Assert.True(eventRaised);
        }

        [Fact]
        public void ExitFullscreen_FromFullscreen_ExitsFullscreen()
        {
            // Arrange
            var pictureBox = new PictureBox();
            var container = new Panel();
            container.Controls.Add(pictureBox);

            _manager.EnterFullscreen(pictureBox);
            Assert.True(_manager.IsFullscreen);

            bool eventRaised = false;
            _manager.OnFullscreenChanged += (s, isFullscreen) => 
            {
                eventRaised = !isFullscreen;
            };

            // Act
            _manager.ExitFullscreen();

            // Assert
            Assert.False(_manager.IsFullscreen);
            Assert.True(eventRaised);
        }

        [Fact]
        public void ToggleFullscreen_InitiallyNotFullscreen_EntersFullscreen()
        {
            // Arrange
            var pictureBox = new PictureBox();
            var container = new Panel();
            container.Controls.Add(pictureBox);

            // Act
            _manager.ToggleFullscreen(pictureBox);

            // Assert
            Assert.True(_manager.IsFullscreen);
        }

        [Fact]
        public void ToggleFullscreen_AlreadyFullscreen_ExitsFullscreen()
        {
            // Arrange
            var pictureBox = new PictureBox();
            var container = new Panel();
            container.Controls.Add(pictureBox);

            _manager.EnterFullscreen(pictureBox);
            Assert.True(_manager.IsFullscreen);

            // Act
            _manager.ToggleFullscreen(pictureBox);

            // Assert
            Assert.False(_manager.IsFullscreen);
        }

        [Fact]
        public void SetPanelVisibility_Panel_SetsVisibility()
        {
            // Act
            _manager.SetPanelVisibility("TestPanel", true);

            // Assert
            Assert.True(_manager.GetPanelVisibility("TestPanel"));
        }

        [Fact]
        public void GetPanelVisibility_UnsetPanel_ReturnsFalse()
        {
            // Act
            var result = _manager.GetPanelVisibility("NonExistentPanel");

            // Assert
            Assert.False(result);
        }

        [Fact]
        public void TogglePanelVisibility_Panel_TogglesVisibility()
        {
            // Arrange
            _manager.SetPanelVisibility("TestPanel", true);

            // Act
            var result = _manager.TogglePanelVisibility("TestPanel");

            // Assert
            Assert.False(result);
            Assert.False(_manager.GetPanelVisibility("TestPanel"));
        }

        [Fact]
        public void UpdateStatus_ValidLabel_UpdatesText()
        {
            // Arrange
            var statusLabel = new Label();
            string testMessage = "Test Status";

            // Act
            _manager.UpdateStatus(statusLabel, testMessage);

            // Assert
            Assert.Contains(testMessage, statusLabel.Text);
        }

        [Fact]
        public void UpdateStatus_NullLabel_DoesNotThrow()
        {
            // Act & Assert
            _manager.UpdateStatus(null, "Test");
        }

        [Fact]
        public void UpdateSignalIndicator_ConnectedStatus_SetsLimeColor()
        {
            // Arrange
            var indicator = new Panel();

            // Act
            _manager.UpdateSignalIndicator(indicator, "connected");

            // Assert - Color is set synchronously for non-Control.InvokeRequired case
            Assert.Equal(Color.Lime, indicator.BackColor);
        }

        [Fact]
        public void UpdateSignalIndicator_ErrorStatus_SetsRedColor()
        {
            // Arrange
            var indicator = new Panel();

            // Act
            _manager.UpdateSignalIndicator(indicator, "error");

            // Assert
            Assert.Equal(Color.Red, indicator.BackColor);
        }

        [Fact]
        public void UpdateSignalIndicator_NullIndicator_DoesNotThrow()
        {
            // Act & Assert
            _manager.UpdateSignalIndicator(null, "connected");
        }
    }
}
