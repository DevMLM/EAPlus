using System.Text.Json;
using EAPlus.Server.Services;
using EAPlus.Shared.Protocol;
using EAPlus.Shared.Protocol.Payloads;

namespace EAPlus.Server.Network;

// Recebe o RequestMessage, despacha para o serviço certo e devolve o ResponseMessage.
public static class RequestRouter
{
    public static ResponseMessage Route(RequestMessage req)
    {
        try
        {
            return req.Command switch
            {
                Command.ListarEventos     => Ok(EventoService.Listar()),
                Command.BuscarEvento      => BuscarEvento(req),
                Command.CadastrarEvento   => CadastrarEvento(req),
                Command.Inscrever         => Inscrever(req),
                Command.RemoverInscricao  => RemoverInscricao(req),
                Command.RemoverEspecifica => RemoverInscricao(req), // admin: mesmo fluxo (email + evento)
                Command.MinhasInscricoes  => MinhasInscricoes(req),
                Command.ListarInscricoes  => Ok(InscricaoService.ListarTodas()),
                Command.ListarFila        => Ok(InscricaoService.ListarFila()),
                Command.MinhaFila         => MinhaFila(req),
                Command.RemoverEvento     => RemoverEvento(req),
                Command.Historico         => Ok(HistoricoService.Listar()),
                Command.Relatorio         => Relatorio(req),
                Command.LoginAdmin        => LoginAdmin(req),
                _ => Erro("Comando desconhecido.")
            };
        }
        catch (Exception ex)
        {
            return Erro("Erro no servidor: " + ex.Message);
        }
    }

    // ---- helpers ----
    private static T Ler<T>(RequestMessage req) =>
        JsonSerializer.Deserialize<T>(req.Payload, ProtocolJson.Options)!;

    private static ResponseMessage Ok(object data) => new()
    {
        Status = ResponseStatus.Ok,
        Data = JsonSerializer.Serialize(data, ProtocolJson.Options)
    };

    private static ResponseMessage Erro(string msg) =>
        new() { Status = ResponseStatus.Erro, Message = msg };

    // ---- handlers ----
    private static ResponseMessage BuscarEvento(RequestMessage req)
    {
        var p = Ler<BuscarEventoPayload>(req);
        var evento = EventoService.Buscar(p.Nome);
        return evento is null ? Erro("Evento nao encontrado.") : Ok(evento);
    }

    private static ResponseMessage CadastrarEvento(RequestMessage req)
    {
        var p = Ler<CadastrarEventoPayload>(req);
        if (string.IsNullOrWhiteSpace(p.Nome) || p.MaxVagas <= 0)
            return Erro("Nome e vagas (>0) sao obrigatorios.");
        var ev = EventoService.Cadastrar(p.Nome, p.Categoria, p.MaxVagas, p.DataRealizacao);
        return new ResponseMessage
        {
            Status = ResponseStatus.Ok,
            Message = $"Evento '{ev.Nome}' cadastrado.",
            Data = JsonSerializer.Serialize(ev, ProtocolJson.Options)
        };
    }

    private static ResponseMessage Inscrever(RequestMessage req)
    {
        var p = Ler<InscreverPayload>(req);
        var (ok, msg) = InscricaoService.Inscrever(p.Email, p.NomeEvento);
        return new ResponseMessage { Status = ok ? ResponseStatus.Ok : ResponseStatus.Erro, Message = msg };
    }

    private static ResponseMessage RemoverInscricao(RequestMessage req)
    {
        var p = Ler<InscreverPayload>(req);
        var (ok, msg) = InscricaoService.Remover(p.Email, p.NomeEvento);
        return new ResponseMessage { Status = ok ? ResponseStatus.Ok : ResponseStatus.Erro, Message = msg };
    }

    private static ResponseMessage MinhasInscricoes(RequestMessage req)
    {
        var p = Ler<EmailPayload>(req);
        return Ok(InscricaoService.ListarPorEmail(p.Email));
    }

    private static ResponseMessage MinhaFila(RequestMessage req)
    {
        var p = Ler<EmailPayload>(req);
        return Ok(InscricaoService.ListarFilaPorEmail(p.Email));
    }

    private static ResponseMessage RemoverEvento(RequestMessage req)
    {
        var p = Ler<BuscarEventoPayload>(req);
        var (ok, msg) = EventoService.Remover(p.Nome);
        return new ResponseMessage { Status = ok ? ResponseStatus.Ok : ResponseStatus.Erro, Message = msg };
    }

    private static ResponseMessage Relatorio(RequestMessage req)
    {
        var p = string.IsNullOrWhiteSpace(req.Payload) ? new RelatorioPayload() : Ler<RelatorioPayload>(req);
        return Ok(RelatorioService.Gerar(p.Tipo, p.DataInicio, p.DataFim));
    }

    private static ResponseMessage LoginAdmin(RequestMessage req)
    {
        var p = Ler<LoginAdminPayload>(req);
        return AuthService.Validar(p.Senha)
            ? new ResponseMessage { Status = ResponseStatus.Ok, Message = "Autenticado." }
            : new ResponseMessage { Status = ResponseStatus.Negado, Message = "Senha incorreta." };
    }
}
