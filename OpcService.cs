// using Opc.Ua;
// using Opc.Ua.Client;

// public class OpcService : IDisposable, IOpcService
// {
//   private Session session;
//   private readonly string url = "opc.tcp://10.1.0.135:54000/";

//   public async Task<object> ReadNodeValueAsync(string nodeId)
//   {
//     await EnsureConnected();
//     var value = session.ReadValue(new NodeId(nodeId));
//     return value.Value;
//   }

//   private async Task EnsureConnected()
//   {
//     if (session != null && session.Connected) return;

//     var config = new ApplicationConfiguration()
//     {
//       ApplicationName = "MyOpcClient",
//       ApplicationType = ApplicationType.Client,
//       ApplicationUri = $"urn:{System.Net.Dns.GetHostName()}:MyOpcClient",
//       SecurityConfiguration = new SecurityConfiguration
//       {
//         ApplicationCertificate = new CertificateIdentifier
//         {
//           StoreType = "Directory",
//           StorePath = "OPC Foundation/CertificateStores/MachineDefault",
//           SubjectName = "MyOpcClient"
//         },
//         TrustedIssuerCertificates = new CertificateTrustList { StoreType = "Directory", StorePath = "OPC Foundation/CertificateStores/UA Certificate Authorities" },
//         TrustedPeerCertificates = new CertificateTrustList { StoreType = "Directory", StorePath = "OPC Foundation/CertificateStores/UA Applications" },
//         RejectedCertificateStore = new CertificateTrustList { StoreType = "Directory", StorePath = "OPC Foundation/CertificateStores/RejectedCertificates" },
//         AutoAcceptUntrustedCertificates = true,
//         RejectSHA1SignedCertificates = false
//       },
//       TransportQuotas = new TransportQuotas { OperationTimeout = 15000 },
//       ClientConfiguration = new ClientConfiguration { DefaultSessionTimeout = 60000 }
//     };

//     await config.Validate(ApplicationType.Client);

//     // ВАЖНО: Проверка и создание сертификата, если его нет
//     bool hasAppCertificate = await config.CheckApplicationInstanceCertificate(false, 2048);
//     if (!hasAppCertificate)
//     {
//       throw new Exception("Не удалось создать сертификат приложения!");
//     }

//     var selectedEndpoint = CoreClientUtils.SelectEndpoint(url, useSecurity: false);

//     session = await Session.Create(
//         config,
//         new ConfiguredEndpoint(null, selectedEndpoint, EndpointConfiguration.Create(config)),
//         false,
//         "MySession",
//         60000,
//         new UserIdentity(new AnonymousIdentityToken()),
//         null
//     );
//   }

//   public void Dispose() => session?.Dispose();
// }