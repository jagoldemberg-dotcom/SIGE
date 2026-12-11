namespace Sige.Reservas.Services;

public interface IMorosidadService
{
    Task<bool> EsMorosoAsync(int departamentoId);
}