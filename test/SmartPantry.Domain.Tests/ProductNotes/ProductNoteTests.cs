using System;
using Shouldly;
using Xunit;

namespace SmartPantry.ProductNotes;

public class ProductNoteTests
{
    private static readonly Guid OwnerId = Guid.NewGuid();
    private static readonly Guid ProductId = Guid.NewGuid();

    [Fact]
    public void Crea_La_Nota_Con_El_Texto_Recortado()
    {
        var note = new ProductNote(Guid.NewGuid(), OwnerId, ProductId, "  comprar sin TACC \n");

        note.OwnerId.ShouldBe(OwnerId);
        note.ProductId.ShouldBe(ProductId);
        note.Text.ShouldBe("comprar sin TACC");
    }

    [Fact]
    public void Acepta_El_Largo_Maximo()
    {
        var text = new string('a', ProductNoteConsts.MaxTextLength);

        new ProductNote(Guid.NewGuid(), OwnerId, ProductId, text).Text.Length.ShouldBe(ProductNoteConsts.MaxTextLength);
    }

    [Fact]
    public void Rechaza_Un_Texto_Mas_Largo_Que_El_Maximo()
    {
        var text = new string('a', ProductNoteConsts.MaxTextLength + 1);

        Should.Throw<ArgumentException>(() => new ProductNote(Guid.NewGuid(), OwnerId, ProductId, text));
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    public void Una_Nota_Guardada_No_Puede_Quedar_Vacia(string text)
    {
        Should.Throw<ArgumentException>(() => new ProductNote(Guid.NewGuid(), OwnerId, ProductId, text));

        var note = new ProductNote(Guid.NewGuid(), OwnerId, ProductId, "no volver a comprar");
        Should.Throw<ArgumentException>(() => note.SetText(text));
        note.Text.ShouldBe("no volver a comprar"); // un texto inválido no cambia la nota
    }

    [Fact]
    public void Exige_Usuario_Y_Producto()
    {
        Should.Throw<ArgumentException>(() => new ProductNote(Guid.NewGuid(), Guid.Empty, ProductId, "nota"));
        Should.Throw<ArgumentException>(() => new ProductNote(Guid.NewGuid(), OwnerId, Guid.Empty, "nota"));
    }

    [Fact]
    public void Cambia_El_Texto()
    {
        var note = new ProductNote(Guid.NewGuid(), OwnerId, ProductId, "comprar la grande");

        note.SetText(" comprar la chica ");

        note.Text.ShouldBe("comprar la chica");
    }

    [Theory]
    [InlineData(null, null)]
    [InlineData("", null)]
    [InlineData(" \n ", null)]
    [InlineData(" nota ", "nota")]
    public void Normaliza_El_Texto(string? text, string? expected)
    {
        ProductNote.NormalizeText(text).ShouldBe(expected);
    }
}
