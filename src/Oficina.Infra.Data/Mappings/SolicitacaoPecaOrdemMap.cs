using Oficina.Domain.Entities;

namespace Oficina.Infra.Data.Mappings;

public sealed class SolicitacaoPecaOrdemMap : EntidadeBaseMap<SolicitacaoPecaOrdem>
{
    public override void Configure(EntityTypeBuilder<SolicitacaoPecaOrdem> b)
    {
        base.Configure(b);
        b.ToTable("solicitacoes_pecas_ordens", "oficina");
        b.Property(x => x.QuantidadeNecessaria).IsRequired();
        b.Property(x => x.QuantidadeRecebida).IsRequired();
        b.Property(x => x.PrazoEstimadoChegada).IsRequired();
        b.Property(x => x.Status).HasConversion<int>().IsRequired();

        b.HasOne(x => x.OrdemServico)
            .WithMany(x => x.SolicitacoesPecas)
            .HasForeignKey(x => x.OrdemServicoId)
            .OnDelete(DeleteBehavior.Restrict);

        b.HasOne(x => x.ItemCatalogo)
            .WithMany()
            .HasForeignKey(x => x.ItemCatalogoId)
            .OnDelete(DeleteBehavior.Restrict);

        b.HasIndex(x => new { x.OrdemServicoId, x.Status });
        b.HasIndex(x => new { x.ItemCatalogoId, x.Status });
    }
}
