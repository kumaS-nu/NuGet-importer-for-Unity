using System;
using System.Collections;
using System.IO;
using System.Net;
using System.Net.Http;
using System.Threading;
using System.Threading.Tasks;

using NUnit.Framework;

using UnityEditor;

using UnityEngine.TestTools;

namespace kumaS.NuGetImporter.Editor.Tests
{
    /// <summary>
    /// <para>Tests of downloading a package. The responses are stubbed.</para>
    /// <para>パッケージのダウンロードのテスト。応答にはスタブを使う。</para>
    /// </summary>
    public class PackageDownloadTest
    {
        private const string PackageName = "Test.Package";
        private const string Version = "1.0.0";

        // The first chunk is smaller than the buffer of FileStream, so it is not on the disk yet when the next chunk is requested.
        private static readonly int[] ChunkSizes = { 1000, 4096, 5000, 81920, 100, 16384 };
        private static readonly byte[] PackageContent = CreatePackageContent();

        private HttpClient _originalClient;
        private TimeSpan _originalRetryInterval;
        private string _saveDirectory;

        private string SavedFile { get => Path.Combine(_saveDirectory, "test.package.1.0.0.nupkg"); }

        [SetUp]
        public void SetUp()
        {
            _originalClient = NuGet._client;
            _originalRetryInterval = NuGet._retryInterval;
            NuGet._retryInterval = TimeSpan.Zero;
            _saveDirectory = FileUtil.GetUniqueTempPathInProject();
            Directory.CreateDirectory(_saveDirectory);
        }

        [TearDown]
        public void TearDown()
        {
            NuGet._client = _originalClient;
            NuGet._retryInterval = _originalRetryInterval;
            Directory.Delete(_saveDirectory, true);
        }

        [UnityTest]
        public IEnumerator ReadingProgressDoesNotChangeTheFileBeingSaved()
        {
            var body = new ChunkedStream(pauseAt: 1);
            SetResponseBodies(_ => body);
            Task download = NuGet.GetPackage(PackageName, Version, _saveDirectory);
            yield return Task.WhenAny(body.Paused, download).AsEnumerator();

            var sizeBeforeReading = new FileInfo(SavedFile).Length;
            NuGet.TryGetDownloadingProgress(PackageName, out _, out _);
            NuGet.GetDownloadingProgress(PackageName);
            var sizeAfterReading = new FileInfo(SavedFile).Length;

            body.Resume();
            yield return download.AsEnumerator();
            Assert.That(sizeAfterReading, Is.EqualTo(sizeBeforeReading));
        }

        [UnityTest]
        public IEnumerator ProgressIsTheSizeOfThePackageAndTheSizeSavedSoFar()
        {
            var body = new ChunkedStream(pauseAt: 2);
            SetResponseBodies(_ => body);
            Task download = NuGet.GetPackage(PackageName, Version, _saveDirectory);
            yield return Task.WhenAny(body.Paused, download).AsEnumerator();

            var isDownloading = NuGet.TryGetDownloadingProgress(PackageName, out var packageSize, out var downloadedSize);
            (long packageSize, long downloadedSize) progress = NuGet.GetDownloadingProgress(PackageName);

            body.Resume();
            yield return download.AsEnumerator();
            Assert.That(isDownloading, Is.True);
            Assert.That((packageSize, downloadedSize), Is.EqualTo(((long)PackageContent.Length, 5096L)));
            Assert.That(progress, Is.EqualTo((packageSize, downloadedSize)));
        }

        [UnityTest]
        public IEnumerator SavedFileIsTheSameAsTheResponseAfterRetryingFromTheMiddle()
        {
            Assume.That(NuGetImporterSettings.Instance.RetryLimit, Is.GreaterThan(0));
            SetResponseBodies(count => count == 0 ? new ChunkedStream(failAt: 3) : new ChunkedStream());
            Task download = NuGet.GetPackage(PackageName, Version, _saveDirectory);
            yield return download.AsEnumerator();
            Assert.That(File.ReadAllBytes(SavedFile), Is.EqualTo(PackageContent));
        }

        [UnityTest]
        public IEnumerator ProgressIsRemovedAfterDownloading()
        {
            SetResponseBodies(_ => new ChunkedStream());
            Task download = NuGet.GetPackage(PackageName, Version, _saveDirectory);
            yield return download.AsEnumerator();
            Assert.That(NuGet.TryGetDownloadingProgress(PackageName, out _, out _), Is.False);
        }

        [UnityTest]
        public IEnumerator ProgressIsRemovedAfterFailingToDownload()
        {
            SetResponseBodies(_ => new ChunkedStream(failAt: 2));
            Task download = NuGet.GetPackage(PackageName, Version, _saveDirectory);
            yield return download.AsEnumerator(false);
            Assert.That(download.Exception?.InnerException, Is.TypeOf<IOException>());
            Assert.That(NuGet.TryGetDownloadingProgress(PackageName, out _, out _), Is.False);
        }

        [UnityTest]
        public IEnumerator ErrorResponseIsThrownWithThePackageAndTheStatusCode()
        {
            SetResponses(_ => CreateErrorResponse(HttpStatusCode.NotFound));
            Task download = NuGet.GetPackage(PackageName, Version, _saveDirectory);
            yield return download.AsEnumerator(false);
            Exception exception = download.Exception?.InnerException;
            Assert.That(exception, Is.TypeOf<HttpRequestException>());
            Assert.That(exception.Message, Does.Contain(PackageName).And.Contain(Version).And.Contain("404"));
        }

        [UnityTest]
        public IEnumerator SavedFileIsTheSameAsTheResponseAfterRetryingFromAnErrorResponse()
        {
            Assume.That(NuGetImporterSettings.Instance.RetryLimit, Is.GreaterThan(0));
            SetResponses(count => count == 0 ? CreateErrorResponse(HttpStatusCode.ServiceUnavailable) : CreateResponse(new ChunkedStream()));
            Task download = NuGet.GetPackage(PackageName, Version, _saveDirectory);
            yield return download.AsEnumerator();
            Assert.That(File.ReadAllBytes(SavedFile), Is.EqualTo(PackageContent));
        }

        [UnityTest]
        public IEnumerator TimeoutCanBeChangedAndPackageCanBeDownloadedAfterFailing()
        {
            SetResponseBodies(_ => new ChunkedStream(failAt: 0));
            Task failure = NuGet.GetPackage(PackageName, Version, _saveDirectory);
            yield return failure.AsEnumerator(false);
            Assert.That(failure.IsFaulted, Is.True);

            yield return NuGet.SetTimeout(TimeSpan.FromSeconds(100)).AsEnumerator();
            SetResponseBodies(_ => new ChunkedStream());
            yield return NuGet.GetPackage(PackageName, Version, _saveDirectory).AsEnumerator();
            Assert.That(File.ReadAllBytes(SavedFile), Is.EqualTo(PackageContent));
        }

        private static byte[] CreatePackageContent()
        {
            var content = new byte[200000];
            new Random(0).NextBytes(content);
            return content;
        }

        /// <param name="getBody">
        /// <para>Returns the body of the response. The argument is the number of requests before this one.</para>
        /// <para>応答の本文を返す。引数は、それまでのリクエストの回数。</para>
        /// </param>
        private static void SetResponseBodies(Func<int, Stream> getBody)
        {
            SetResponses(count => CreateResponse(getBody(count)));
        }

        /// <param name="getResponse">
        /// <para>Returns the response. The argument is the number of requests before this one.</para>
        /// <para>応答を返す。引数は、それまでのリクエストの回数。</para>
        /// </param>
        private static void SetResponses(Func<int, HttpResponseMessage> getResponse)
        {
            NuGet._client = new HttpClient(new StubHandler(getResponse));
        }

        private static HttpResponseMessage CreateResponse(Stream body)
        {
            var content = new StreamContent(body);
            content.Headers.ContentLength = PackageContent.Length;
            return new HttpResponseMessage(HttpStatusCode.OK) { Content = content };
        }

        private static HttpResponseMessage CreateErrorResponse(HttpStatusCode statusCode)
        {
            return new HttpResponseMessage(statusCode) { Content = new StringContent("<Error />") };
        }

        private sealed class StubHandler : HttpMessageHandler
        {
            private readonly Func<int, HttpResponseMessage> _getResponse;
            private int _requestCount;

            internal StubHandler(Func<int, HttpResponseMessage> getResponse)
            {
                _getResponse = getResponse;
            }

            protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
            {
                return Task.FromResult(_getResponse(_requestCount++));
            }
        }

        /// <summary>
        /// <para>Stream that returns the content of the package in the sizes of <see cref="ChunkSizes"/>. It can pause or fail when the specified chunk is read.</para>
        /// <para>パッケージの内容を<see cref="ChunkSizes"/>の大きさに区切って返すストリーム。指定した区切りを読むときに、止めたり失敗させたりできる。</para>
        /// </summary>
        private sealed class ChunkedStream : Stream
        {
            private readonly int _pauseAt;
            private readonly int _failAt;
            private readonly TaskCompletionSource<bool> _paused = new TaskCompletionSource<bool>(TaskCreationOptions.RunContinuationsAsynchronously);
            private readonly TaskCompletionSource<bool> _resumed = new TaskCompletionSource<bool>(TaskCreationOptions.RunContinuationsAsynchronously);
            private int _chunkIndex;
            private int _position;

            internal ChunkedStream(int pauseAt = -1, int failAt = -1)
            {
                _pauseAt = pauseAt;
                _failAt = failAt;
            }

            internal Task Paused { get => _paused.Task; }

            public override bool CanRead { get => true; }

            public override bool CanSeek { get => false; }

            public override bool CanWrite { get => false; }

            public override long Length { get => throw new NotSupportedException(); }

            public override long Position
            {
                get => throw new NotSupportedException();
                set => throw new NotSupportedException();
            }

            internal void Resume()
            {
                _resumed.SetResult(true);
            }

            public override async Task<int> ReadAsync(byte[] buffer, int offset, int count, CancellationToken cancellationToken)
            {
                if (_chunkIndex == _pauseAt)
                {
                    _paused.SetResult(true);
                    await _resumed.Task.ConfigureAwait(false);
                }

                if (_chunkIndex == _failAt)
                {
                    throw new IOException("The connection was lost.");
                }

                var restSize = PackageContent.Length - _position;
                var chunkSize = _chunkIndex < ChunkSizes.Length ? ChunkSizes[_chunkIndex] : restSize;
                var readSize = Math.Min(Math.Min(chunkSize, restSize), count);
                Array.Copy(PackageContent, _position, buffer, offset, readSize);
                _position += readSize;
                _chunkIndex++;
                return readSize;
            }

            public override int Read(byte[] buffer, int offset, int count)
            {
                throw new NotSupportedException();
            }

            public override void Flush() { }

            public override long Seek(long offset, SeekOrigin origin)
            {
                throw new NotSupportedException();
            }

            public override void SetLength(long value)
            {
                throw new NotSupportedException();
            }

            public override void Write(byte[] buffer, int offset, int count)
            {
                throw new NotSupportedException();
            }
        }
    }
}
