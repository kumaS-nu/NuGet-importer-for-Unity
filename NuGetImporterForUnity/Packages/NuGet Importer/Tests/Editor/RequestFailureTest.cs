using System;
using System.Collections;
using System.Net;
using System.Net.Http;
using System.Threading;
using System.Threading.Tasks;

using kumaS.NuGetImporter.Editor.DataClasses;

using NUnit.Framework;

using UnityEngine.TestTools;

namespace kumaS.NuGetImporter.Editor.Tests
{
    /// <summary>
    /// <para>Tests that a failed request and a change of the timeout do not affect the other requests. The responses are stubbed.</para>
    /// <para>失敗した通信とタイムアウトの変更が、ほかの通信に影響しないことのテスト。応答にはスタブを使う。</para>
    /// </summary>
    public class RequestFailureTest
    {
        private const string PackageName = "Test.Package";
        private const string Version = "1.0.0";
        private const string FirstPageUrl = "https://stub.test/page0.json";
        private const string SecondPageUrl = "https://stub.test/page1.json";

        // A PNG image of one pixel.
        private const string IconContent = "iVBORw0KGgoAAAANSUhEUgAAAAEAAAABCAYAAAAfFcSJAAAADUlEQVR42mNk+M9QDwADhgGAWjR9awAAAABJRU5ErkJggg==";

        private HttpClient _originalClient;
        private HttpClient _originalIconClient;
        private TimeSpan _originalRetryInterval;

        [SetUp]
        public void SetUp()
        {
            _originalClient = NuGet._client;
            _originalIconClient = PackageDataExtensionToGUI._client;
            _originalRetryInterval = NuGet._retryInterval;
            NuGet._retryInterval = TimeSpan.Zero;
            NuGet.DeleteCache();
            PackageDataExtensionToGUI.DeleteCache();
        }

        [TearDown]
        public void TearDown()
        {
            NuGet._client = _originalClient;
            PackageDataExtensionToGUI._client = _originalIconClient;
            NuGet._retryInterval = _originalRetryInterval;
            NuGet.DeleteCache();
            PackageDataExtensionToGUI.DeleteCache();
        }

        [UnityTest]
        [Timeout(10000)]
        public IEnumerator SearchSucceedsAfterInvalidResponse()
        {
            SetResponses(_ => CreateResponse("<html></html>"));
            Task<SearchResult> failure = NuGet.SearchPackage(PackageName);
            yield return failure.AsEnumerator(false);
            Assert.That(failure.IsFaulted, Is.True);

            SetResponses(CreateSuccessfulResponse);
            Task<SearchResult> search = NuGet.SearchPackage(PackageName);
            yield return search.AsEnumerator();
            Assert.That(search.Result.data[0].id, Is.EqualTo(PackageName));
        }

        [UnityTest]
        [Timeout(10000)]
        public IEnumerator GettingCatalogSucceedsAfterInvalidResponse()
        {
            SetResponses(_ => CreateResponse("<html></html>"));
            yield return FailToGetCatalogAndGetItAgain();
        }

        [UnityTest]
        [Timeout(10000)]
        public IEnumerator GettingCatalogSucceedsAfterFailingToGetOnePage()
        {
            SetResponses(url => url == SecondPageUrl ? CreateErrorResponse() : CreateSuccessfulResponse(url));
            yield return FailToGetCatalogAndGetItAgain();
        }

        [UnityTest]
        [Timeout(10000)]
        public IEnumerator GettingCatalogRetriesPageThatFailedOnce()
        {
            var secondPageRequestCount = 0;
            SetResponses(url => url == SecondPageUrl && ++secondPageRequestCount == 1 ? CreateErrorResponse() : CreateSuccessfulResponse(url));
            Task<Catalog> catalog = NuGet.GetCatalog(PackageName);
            yield return catalog.AsEnumerator();
            Assert.That(catalog.IsCompleted, Is.True);
            Assert.That(catalog.Result.GetAllCatalogEntry(), Has.Length.EqualTo(2));
            Assert.That(secondPageRequestCount, Is.EqualTo(2));
        }

        [UnityTest]
        [Timeout(10000)]
        public IEnumerator AllCallersGettingTheSameCatalogReceiveTheErrorOfTheRequest()
        {
            var isSecondPageReady = new TaskCompletionSource<bool>();
            SetResponses(async url =>
            {
                if (url != SecondPageUrl)
                {
                    return await CreateSuccessfulResponse(url);
                }
                await isSecondPageReady.Task;
                return await CreateErrorResponse();
            });
            Task<Catalog> first = NuGet.GetCatalog(PackageName);
            Task<Catalog> second = NuGet.GetCatalog(PackageName);
            isSecondPageReady.SetResult(true);
            yield return first.AsEnumerator(false);
            yield return second.AsEnumerator(false);
            Assert.That(first.Exception?.InnerException, Is.TypeOf<HttpRequestException>());
            Assert.That(second.Exception?.InnerException, Is.TypeOf<HttpRequestException>());
        }

        [UnityTest]
        [Timeout(10000)]
        public IEnumerator TimeoutCanBeChangedAfterFailingToSearch()
        {
            yield return ChangeTimeoutAfterFailure(() => NuGet.SearchPackage(PackageName));
        }

        [UnityTest]
        [Timeout(10000)]
        public IEnumerator TimeoutCanBeChangedAfterFailingToGetCatalog()
        {
            yield return ChangeTimeoutAfterFailure(() => NuGet.GetCatalog(PackageName));
        }

        [UnityTest]
        [Timeout(10000)]
        public IEnumerator TimeoutCanBeChangedDuringSearchThatFails()
        {
            yield return ChangeTimeoutDuringRequestThatFails(() => NuGet.SearchPackage(PackageName));
        }

        [UnityTest]
        [Timeout(10000)]
        public IEnumerator TimeoutCanBeChangedDuringGettingCatalogThatFails()
        {
            yield return ChangeTimeoutDuringRequestThatFails(() => NuGet.GetCatalog(PackageName));
        }

        // The interval of retrying to get an icon is fixed, so this test takes as many seconds as the retry limit.
        [UnityTest]
        [Timeout(20000)]
        public IEnumerator TimeoutCanBeChangedDuringGettingIconThatFails()
        {
            var isResponseReady = new TaskCompletionSource<bool>();
            SetIconResponses(async _ =>
            {
                await isResponseReady.Task;
                return await CreateErrorResponse();
            });
            Catalog catalog = CreateCatalogWithIcon("https://stub.test/icon.png");
            Task failure = catalog.GetIcon(Version);
            Task timeoutChange = PackageDataExtensionToGUI.SetTimeout(TimeSpan.FromSeconds(200));
            isResponseReady.SetResult(true);
            yield return failure.AsEnumerator(false);
            Assert.That(failure.IsFaulted, Is.True);

            yield return timeoutChange.AsEnumerator();
            Assert.That(PackageDataExtensionToGUI._client.Timeout, Is.EqualTo(TimeSpan.FromSeconds(200)));
            SetIconResponses(_ => CreateIconResponse());
            yield return catalog.GetIcon(Version).AsEnumerator();
            Assert.That(catalog.icon != null, Is.True);
        }

        [UnityTest]
        [Timeout(10000)]
        public IEnumerator PackagesWithTheSameIconCanGetItDuringChangeOfTimeout()
        {
            var isResponseReady = new TaskCompletionSource<bool>();
            SetIconResponses(async _ =>
            {
                await isResponseReady.Task;
                return await CreateIconResponse();
            });

            async Task ChangeTimeout()
            {
                await PackageDataExtensionToGUI.SetTimeout(TimeSpan.FromSeconds(200));
                // The change replaced the stubbed client. Without Task.Yield, the first request would end before the second one starts.
                SetIconResponses(async _ =>
                {
                    await Task.Yield();
                    return await CreateIconResponse();
                });
            }

            Task requestInProgress = CreateCatalogWithIcon("https://stub.test/other.png").GetIcon(Version);
            Task timeoutChange = ChangeTimeout();
            Catalog first = CreateCatalogWithIcon("https://stub.test/icon.png");
            Catalog second = CreateCatalogWithIcon("https://stub.test/icon.png");
            Task gettingIcons = Task.WhenAll(first.GetIcon(Version), second.GetIcon(Version));
            isResponseReady.SetResult(true);
            yield return Task.WhenAll(requestInProgress, timeoutChange, gettingIcons).AsEnumerator();
            Assert.That(first.icon != null, Is.True);
            Assert.That(second.icon, Is.SameAs(first.icon));
        }

        private static IEnumerator FailToGetCatalogAndGetItAgain()
        {
            Task<Catalog> failure = NuGet.GetCatalog(PackageName);
            yield return failure.AsEnumerator(false);
            Assert.That(failure.IsFaulted, Is.True);

            SetResponses(CreateSuccessfulResponse);
            Task<Catalog> catalog = NuGet.GetCatalog(PackageName);
            yield return catalog.AsEnumerator();
            // This is reached even after the timeout of the test, and Result of a task in progress blocks the editor.
            Assert.That(catalog.IsCompleted, Is.True);
            Assert.That(catalog.Result.GetAllCatalogEntry(), Has.Length.EqualTo(2));
        }

        private static IEnumerator ChangeTimeoutAfterFailure(Func<Task> request)
        {
            SetResponses(_ => CreateErrorResponse());
            Task failure = request();
            yield return failure.AsEnumerator(false);
            Assert.That(failure.IsFaulted, Is.True);

            yield return NuGet.SetTimeout(TimeSpan.FromSeconds(200)).AsEnumerator();
            yield return AssertTimeoutIsChangedAndRequestSucceeds(request);
        }

        private static IEnumerator ChangeTimeoutDuringRequestThatFails(Func<Task> request)
        {
            var isResponseReady = new TaskCompletionSource<bool>();
            SetResponses(async _ =>
            {
                await isResponseReady.Task;
                return await CreateErrorResponse();
            });
            Task failure = request();
            Task timeoutChange = NuGet.SetTimeout(TimeSpan.FromSeconds(200));
            isResponseReady.SetResult(true);
            yield return failure.AsEnumerator(false);
            Assert.That(failure.IsFaulted, Is.True);

            yield return timeoutChange.AsEnumerator();
            yield return AssertTimeoutIsChangedAndRequestSucceeds(request);
        }

        private static IEnumerator AssertTimeoutIsChangedAndRequestSucceeds(Func<Task> request)
        {
            Assert.That(NuGet._client.Timeout, Is.EqualTo(TimeSpan.FromSeconds(200)));
            SetResponses(CreateSuccessfulResponse);
            yield return request().AsEnumerator();
        }

        /// <param name="getResponse">
        /// <para>Returns the response. The argument is the requested URL.</para>
        /// <para>応答を返す。引数は、リクエストされたURL。</para>
        /// </param>
        private static void SetResponses(Func<string, Task<HttpResponseMessage>> getResponse)
        {
            NuGet._client = new HttpClient(new StubHandler(getResponse));
        }

        /// <param name="getResponse">
        /// <para>Returns the response to the request of an icon. The argument is the requested URL.</para>
        /// <para>アイコンのリクエストへの応答を返す。引数は、リクエストされたURL。</para>
        /// </param>
        private static void SetIconResponses(Func<string, Task<HttpResponseMessage>> getResponse)
        {
            PackageDataExtensionToGUI._client = new HttpClient(new StubHandler(getResponse));
        }

        private static Catalog CreateCatalogWithIcon(string iconUrl)
        {
            var catalogEntry = new Catalogentry { version = Version, iconUrl = iconUrl };
            return new Catalog { items = new[] { new Item { items = new[] { new Item1 { catalogEntry = catalogEntry } } } } };
        }

        private static Task<HttpResponseMessage> CreateSuccessfulResponse(string url)
        {
            if (url == FirstPageUrl || url == SecondPageUrl)
            {
                return CreateResponse("{\"items\":[{\"catalogEntry\":{\"id\":\"" + PackageName + "\"}}]}");
            }

            return CreateResponse(
                url.EndsWith("/index.json")
                    ? "{\"items\":[{\"@id\":\"" + FirstPageUrl + "\"},{\"@id\":\"" + SecondPageUrl + "\"}]}"
                    : "{\"data\":[{\"id\":\"" + PackageName + "\"}]}"
            );
        }

        private static Task<HttpResponseMessage> CreateResponse(string body)
        {
            return Task.FromResult(new HttpResponseMessage(HttpStatusCode.OK) { Content = new StringContent(body) });
        }

        private static Task<HttpResponseMessage> CreateIconResponse()
        {
            var content = new ByteArrayContent(Convert.FromBase64String(IconContent));
            return Task.FromResult(new HttpResponseMessage(HttpStatusCode.OK) { Content = content });
        }

        private static Task<HttpResponseMessage> CreateErrorResponse()
        {
            return Task.FromResult(new HttpResponseMessage(HttpStatusCode.InternalServerError));
        }

        private sealed class StubHandler : HttpMessageHandler
        {
            private readonly Func<string, Task<HttpResponseMessage>> _getResponse;

            internal StubHandler(Func<string, Task<HttpResponseMessage>> getResponse)
            {
                _getResponse = getResponse;
            }

            protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
            {
                return _getResponse(request.RequestUri.ToString());
            }
        }
    }
}
