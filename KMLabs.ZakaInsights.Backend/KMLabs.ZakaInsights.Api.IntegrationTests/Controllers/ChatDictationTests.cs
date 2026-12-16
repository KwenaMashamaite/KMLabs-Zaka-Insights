using KMLabs.ZakaInsights.Agents.Interfaces;
using KMLabs.ZakaInsights.Agents.Services;
using KMLabs.ZakaInsights.Api.Controllers;
using KMLabs.ZakaInsights.DTOs.Agent;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Logging.Abstractions;
using NSubstitute;
using System.Buffers.Binary;

namespace KMLabs.ZakaInsights.Api.IntegrationTests.Controllers;

/// <summary>Verifies dictation validation and provider behavior without using real audio or credentials.</summary>
public sealed class ChatDictationTests
{
    [TestCase(4_000, true)]
    [TestCase(3_999, false)]
    [TestCase(960_000, true)]
    [TestCase(960_001, false)]
    public void IsValid_ExactDurationBoundaries_AcceptsOnlySupportedLength(int samples, bool isValid)
    {
        Assert.That(ChatDictationWav.IsValid(CreateWave(samples)), Is.EqualTo(isValid));
    }

    [Test]
    public async Task Transcribe_ValidatedWave_ReturnsTextOnceAndClearsTemporaryBuffer()
    {
        Assert.That(typeof(ChatDictationController).IsDefined(typeof(AuthorizeAttribute), true), Is.True);
        var audio = CreateWave(4000);
        audio[44] = 7;
        var provider = Substitute.For<IChatDictationProvider>();
        provider.IsAvailable.Returns(true);
        ArraySegment<byte> uploadedBuffer = default;
        provider.TranscribeAsync(Arg.Any<Stream>(), Arg.Any<CancellationToken>()).Returns(call =>
        {
            var buffer = (MemoryStream)call.ArgAt<Stream>(0);
            Assert.Multiple(() =>
            {
                Assert.That(buffer.Position, Is.Zero);
                Assert.That(buffer.Length, Is.EqualTo(audio.Length));
            });
            Assert.That(buffer.TryGetBuffer(out uploadedBuffer), Is.True);
            Assert.That(uploadedBuffer.Array![44], Is.EqualTo(7));
            return Task.FromResult("Recognized speech");
        });

        var controller = CreateController(provider, audio);
        var result = await controller.Transcribe(CancellationToken.None);
        var payload = (result.Result as OkObjectResult)?.Value as ChatDictationResult;

        Assert.Multiple(() =>
        {
            Assert.That(payload?.Text, Is.EqualTo("Recognized speech"));
            Assert.That(uploadedBuffer.Array?.All(value => value == 0), Is.True);
        });

        await provider.Received(1).TranscribeAsync(Arg.Any<Stream>(), Arg.Any<CancellationToken>());
    }

    [Test]
    public async Task Transcribe_InvalidHeader_ReturnsValidationWithoutContactingProvider()
    {
        var provider = Substitute.For<IChatDictationProvider>();
        provider.IsAvailable.Returns(true);
        var audio = CreateWave(4000);
        audio[34] = 32;

        var result = await CreateController(provider, audio).Transcribe(CancellationToken.None);

        Assert.That(result.Result, Is.TypeOf<BadRequestObjectResult>());
        await provider.DidNotReceive().TranscribeAsync(Arg.Any<Stream>(), Arg.Any<CancellationToken>());
    }

    [Test]
    public async Task Transcribe_ProviderFailure_ReturnsSafeBadGatewayWithoutProviderMessage()
    {
        var provider = Substitute.For<IChatDictationProvider>();
        provider.IsAvailable.Returns(true);
        provider.TranscribeAsync(Arg.Any<Stream>(), Arg.Any<CancellationToken>())
            .Returns(Task.FromException<string>(new HttpRequestException("private provider response")));

        var result = await CreateController(provider, CreateWave(4000)).Transcribe(CancellationToken.None);

        Assert.That((result.Result as StatusCodeResult)?.StatusCode, Is.EqualTo(502));
    }

    [Test]
    public void Transcribe_CancelledUpload_DoesNotCallTheProvider()
    {
        var provider = Substitute.For<IChatDictationProvider>();
        provider.IsAvailable.Returns(true);
        var controller = CreateController(provider, CreateWave(4000));
        using var source = new CancellationTokenSource();
        source.Cancel();

        Assert.CatchAsync<OperationCanceledException>(async () => await controller.Transcribe(source.Token));
        _ = provider.DidNotReceive().TranscribeAsync(Arg.Any<Stream>(), Arg.Any<CancellationToken>());
    }

    private static ChatDictationController CreateController(IChatDictationProvider provider, byte[] audio)
    {
        var context = new DefaultHttpContext();
        context.Request.ContentLength = audio.Length;
        context.Request.Body = new MemoryStream(audio);
        return new ChatDictationController(provider, NullLogger<ChatDictationController>.Instance)
        {
            ControllerContext = new ControllerContext { HttpContext = context }
        };
    }

    private static byte[] CreateWave(int samples)
    {
        var bytes = new byte[44 + samples * 2];
        "RIFF"u8.CopyTo(bytes);
        BinaryPrimitives.WriteInt32LittleEndian(bytes.AsSpan(4), bytes.Length - 8);
        "WAVEfmt "u8.CopyTo(bytes.AsSpan(8));
        BinaryPrimitives.WriteInt32LittleEndian(bytes.AsSpan(16), 16);
        BinaryPrimitives.WriteUInt16LittleEndian(bytes.AsSpan(20), 1);
        BinaryPrimitives.WriteUInt16LittleEndian(bytes.AsSpan(22), 1);
        BinaryPrimitives.WriteInt32LittleEndian(bytes.AsSpan(24), 16000);
        BinaryPrimitives.WriteInt32LittleEndian(bytes.AsSpan(28), 32000);
        BinaryPrimitives.WriteUInt16LittleEndian(bytes.AsSpan(32), 2);
        BinaryPrimitives.WriteUInt16LittleEndian(bytes.AsSpan(34), 16);
        "data"u8.CopyTo(bytes.AsSpan(36));
        BinaryPrimitives.WriteInt32LittleEndian(bytes.AsSpan(40), bytes.Length - 44);
        return bytes;
    }
}
