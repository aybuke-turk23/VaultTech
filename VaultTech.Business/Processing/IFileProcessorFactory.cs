namespace VaultTech.Business.Processing;

/// <summary>Factory deseni: hangi adımların hatta gireceğine göre zinciri kurar.</summary>
public interface IFileProcessorFactory
{
    IFileProcessor Create(ProcessingSteps steps = ProcessingSteps.Standard);
}
