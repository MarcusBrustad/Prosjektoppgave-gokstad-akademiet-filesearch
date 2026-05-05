using FileSearch.Core.Configuration;

namespace FileSearch.Core.Services.Interfaces;

public interface IReconciliationWorkerService
{
	Task ReconcileAsync(CancellationToken ct = default);
}