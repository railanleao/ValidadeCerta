using Microsoft.AspNetCore.Mvc;
using ValidadeCerta.Domain.Common;
using ValidadeCerta.Web.Identity;

namespace ValidadeCerta.Web.Reservations;

public static class CheckInEndpoints
{
    public static IEndpointConventionBuilder MapCheckInEndpoints(this IEndpointRouteBuilder endpoints)
        => endpoints.MapPost("/q/{token}/confirmar", async (
                string token,
                [FromForm] Guid? reservationId,
                HttpContext context,
                [FromServices] ReservationService reservations) =>
            {
                try
                {
                    var confirmed = await reservations.ConfirmByQrAsync(token, context.User.GetUserId(), reservationId);
                    return TypedResults.LocalRedirect($"~/{ReservationService.MyReservationsPath}?retirada={confirmed}");
                }
                catch (DomainException)
                {
                    return TypedResults.LocalRedirect($"~/{ReservationService.CheckInPath(Uri.EscapeDataString(token))}?erro=1");
                }
            })
            .RequireAuthorization();
}
