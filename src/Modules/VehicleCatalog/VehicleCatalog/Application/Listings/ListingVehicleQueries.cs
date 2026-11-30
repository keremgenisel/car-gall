using CarGallery.Modules.VehicleCatalog.Contracts.Listings;
using CarGallery.Modules.VehicleCatalog.Domain;
using CarGallery.Modules.VehicleCatalog.Infrastructure;
using Microsoft.EntityFrameworkCore;

namespace CarGallery.Modules.VehicleCatalog.Application.Listings;

/// <summary>`0032` D6 — tek sorgu, tek kolon: <c>listings.vehicle_id</c>.</summary>
internal sealed class ListingVehicleQueries(VehicleCatalogDbContext context) : IListingVehicleQueries
{
    public async Task<Guid?> FindVehicleIdAsync(Guid listingId, CancellationToken cancellationToken)
    {
        ListingId id = new(listingId);

        return await context.Listings
            .AsNoTracking()
            .Where(listing => listing.Id == id)
            .Select(listing => (Guid?)listing.VehicleId.Value)
            .SingleOrDefaultAsync(cancellationToken);
    }
}
