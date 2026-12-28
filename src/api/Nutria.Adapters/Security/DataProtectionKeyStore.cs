using System.Xml.Linq;
using Marten;
using Microsoft.AspNetCore.DataProtection.Repositories;

namespace Nutria.Adapters.Security;

/// <summary>
/// Keeps the keys that sign the login cookie in the database. The container loses its disk when it shuts down,
/// and a new key would sign everyone out.
/// </summary>
public class DataProtectionKeyStore(IDocumentStore store) : IXmlRepository
{
    public IReadOnlyCollection<XElement> GetAllElements() =>
        Task.Run(async () =>
        {
            await using var session = store.QuerySession();
            var keys = await session.Query<DataProtectionKey>().ToListAsync();

            return keys.Select(key => XElement.Parse(key.Xml)).ToList();
        }).GetAwaiter().GetResult();

    public void StoreElement(XElement element, string friendlyName) =>
        Task.Run(async () =>
        {
            await using var session = store.LightweightSession();
            session.Store(new DataProtectionKey(friendlyName, element.ToString(SaveOptions.DisableFormatting)));
            await session.SaveChangesAsync();
        }).GetAwaiter().GetResult();
}
