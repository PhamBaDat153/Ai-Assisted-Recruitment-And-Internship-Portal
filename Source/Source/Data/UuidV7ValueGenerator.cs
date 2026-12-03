using Microsoft.EntityFrameworkCore.ChangeTracking;
using Microsoft.EntityFrameworkCore.ValueGeneration;

namespace Source.Data;

/// <summary>
/// Sinh khóa chính UUIDv7 (Guid.CreateVersion7) cho mọi entity có khóa Guid.
/// EF gọi generator này khi Add() một entity mới có Id = Guid.Empty.
/// </summary>
public class UuidV7ValueGenerator : ValueGenerator<Guid>
{
    public override bool GeneratesTemporaryValues => false;

    public override Guid Next(EntityEntry entry) => Guid.CreateVersion7();
}
