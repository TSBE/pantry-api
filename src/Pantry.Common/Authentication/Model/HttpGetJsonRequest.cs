using System.Net.Http.Headers;

namespace Pantry.Common.Authentication.Model;

internal sealed class HttpGetJsonRequest : HttpRequestMessage
{
    public HttpGetJsonRequest(string address)
    {
        Headers.Accept.Clear();
        Headers.Accept.Add(new MediaTypeWithQualityHeaderValue("application/json"));
        Address = address;
        Method = HttpMethod.Get;
        RequestUri = new(address);
    }

    /// <summary>
    /// Gets or sets the endpoint address (you can also set the RequestUri instead or leave blank to use the HttpClient base address).
    /// </summary>
    /// <value>
    /// The address.
    /// </value>
    public string Address { get; set; }
}
