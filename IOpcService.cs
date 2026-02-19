public interface IOpcService
{
  Task<object> ReadNodeValueAsync(string nodeId);
}