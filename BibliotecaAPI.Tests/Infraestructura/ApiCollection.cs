namespace BibliotecaAPI.Tests.Infraestructura;

/// <summary>
/// Todas las clases de test marcadas con [Collection("Api")] comparten una única
/// instancia de la API y de la base de datos, en lugar de arrancar una por clase.
/// </summary>
[CollectionDefinition("Api")]
public class ApiCollection : ICollectionFixture<BibliotecaApiFactory>
{
}
