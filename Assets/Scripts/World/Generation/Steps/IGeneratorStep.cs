using System.Collections;

public interface IGeneratorStep
{
  int Priority { get; }
  IEnumerator Process(WorldContext context);
}