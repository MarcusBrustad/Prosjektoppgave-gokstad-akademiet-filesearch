using FileSearch.Core.Configuration;

namespace FileSearch.Core.Services.Interfaces;

public interface IReconciliationService
{
	Task ReconcileAsync(CancellationToken ct = default);
}