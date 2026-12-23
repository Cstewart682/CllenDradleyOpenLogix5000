using OpenLogix5000.Core;
using OpenLogix5000.Core.Model;
using OpenLogix5000.App.Ui;

namespace OpenLogix5000.App;

internal static class Program
{
    [STAThread]
    private static void Main(string[] args)
    {
        ApplicationConfiguration.Initialize();

        // Headless render self-test: paints a sample routine to a PNG so the graphical ladder
        // canvas can be inspected without a display (OpenLogix5000.exe --render-selftest [path]).
        int renderIdx = Array.FindIndex(args, a => a == "--render-selftest");
        if (renderIdx >= 0)
        {
            string output = renderIdx + 1 < args.Length ? args[renderIdx + 1] : "ladder-selftest.png";
            RenderSelfTest(output);
            return;
        }

        Application.Run(new MainForm());
    }

    // ------------------------------------------------------------------
    // --render-selftest
    // ------------------------------------------------------------------

    private static InstructionInstance Ins(string mnemonic, params string[] operands)
    {
        var i = new InstructionInstance { Mnemonic = mnemonic };
        foreach (var o in operands) i.Operands.Add(o);
        return i;
    }

    private static RungNode Seq(params RungNode[] elements)
    {
        var s = new RungSequence();
        foreach (var e in elements) s.Elements.Add(e);
        return s;
    }

    private static RungNode Par(params RungNode[] branches)
    {
        var p = new RungParallel();
        foreach (var b in branches) p.Branches.Add(b);
        return p;
    }

    private static RungNode Instr(string mnemonic, params string[] operands) =>
        new InstructionNode { Instruction = Ins(mnemonic, operands) };

    private static void RenderSelfTest(string outputPath)
    {
        var content = new LadderContent();

        // Rung 1 — seal-in: (Start OR Motor) AND NOT Stop -> Motor. Exercises a parallel branch
        // inside a series chain plus contact and coil symbols.
        content.Rungs.Add(new LadderRung
        {
            Number = 1,
            Root = Seq(Par(Seq(Instr("XIC", "Start")), Seq(Instr("XIC", "Motor"))), Instr("XIO", "Stop"), Instr("OTE", "Motor")),
        });

        // Rung 2 — sensor drives a timer box (TON).
        content.Rungs.Add(new LadderRung
        {
            Number = 2,
            Root = Seq(Instr("XIC", "Sensor"), Instr("TON", "Timer1", "1000")),
        });

        // Rung 3 — parallel compare branches driving coils (boxes + contacts).
        content.Rungs.Add(new LadderRung
        {
            Number = 3,
            Root = Par(
                Seq(Instr("LES", "Temp", "Limit"), Instr("OTE", "Alarm")),
                Seq(Instr("GEQ", "Speed", "Target"), Instr("OTE", "Run"))),
        });

        var ctrl = new LadderCanvasControl { Content = content };

        // Show the click-selection highlight by selecting rung 2's TON instruction.
        if (content.Rungs[1].Root is RungSequence rung2 && rung2.Elements.Count > 1 && rung2.Elements[1] is InstructionNode ton)
            ctrl.SelectInstruction(ton);

        int w = Math.Max(320, (int)ctrl.AutoScrollMinSize.Width);
        int h = Math.Max(160, (int)ctrl.AutoScrollMinSize.Height);

        using (var bmp = new System.Drawing.Bitmap(w, h))
        using (var g = System.Drawing.Graphics.FromImage(bmp))
        {
            g.Clear(System.Drawing.Color.White);
            ctrl.PaintLadder(g);
            bmp.Save(outputPath, System.Drawing.Imaging.ImageFormat.Png);
        }

        Console.WriteLine($"Saved render self-test to {outputPath} ({w}x{h}).");
    }
}