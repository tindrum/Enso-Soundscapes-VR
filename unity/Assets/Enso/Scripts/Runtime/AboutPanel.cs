// Enso Soundscapes (Unity port) — what is on the About panel, which pops out of Hatch 3: who made the original
// app and where to find it, then everything else that Enso is built from.
// To change the words, edit them here. A line has to fit the panel, since nothing wraps by itself.
using UnityEngine;

namespace Enso.UnityApp
{
    public sealed class AboutPanel : PanelContent
    {
        const float Margin = 0.05f;

        public override void Build(PopOutPanel panel, Transform page)
        {
            float width = panel.Width, y = panel.Height / 2 - PopOutPanel.BarHeight;

            void Line(string text, float size, Color color, float gap)
            {
                y -= gap + size / 2;
                Ui3D.PanelText(page, text, size, color, new Vector2(-width / 2 + Margin, y), TextAnchor.MiddleLeft);
                y -= size / 2;
            }

            void Rule()
            {
                y -= 0.045f;
                Ui3D.Quad(page, "Rule", new Vector2(width - 2 * Margin, 0.002f), Ui3D.ButtonHover, new Vector3(0, y, Ui3D.PartOut), false);
            }

            Line("Original app created by", 0.031f, Ui3D.MutedText, 0.053f);
            Line("Bill Tribble", 0.08f, Color.white, 0.014f);
            Line("Enso Soundscapes is Bill's generative music app for", 0.031f, Ui3D.TextColor, 0.026f);
            Line("the web. The music you hear follows its design.", 0.031f, Ui3D.TextColor, 0.012f);
            Line("Play the original in any web browser:", 0.028f, Ui3D.MutedText, 0.035f);
            Line("enso.btribble.com", 0.05f, Ui3D.Accent, 0.012f);
            Line("Source code, shared under the MIT license:", 0.028f, Ui3D.MutedText, 0.029f);
            Line("github.com/BillTribble/Enso-Soundscapes", 0.038f, Ui3D.Accent, 0.012f);

            Rule();
            Line("Inspired by", 0.026f, Ui3D.MutedText, 0.035f);
            Line("The ambient and generative music of Brian Eno", 0.031f, Ui3D.TextColor, 0.009f);

            Line("VR version", 0.026f, Ui3D.MutedText, 0.031f);
            Line("Made by tindrum, with Claude", 0.031f, Ui3D.TextColor, 0.009f);
            Line("github.com/tindrum/Enso-Soundscapes-VR", 0.028f, Ui3D.Accent, 0.009f);

            Rule();
            Line("Piano: Salamander Grand Piano V3 by Alexander Holm, CC BY 3.0", 0.024f, Ui3D.MutedText, 0.035f);
            Line("Moon: Apollo 15 landing site model by NASA", 0.024f, Ui3D.MutedText, 0.014f);
            Line("Controllers: Valve OpenXR Utilities, BSD 3-Clause, and Unity glTFast", 0.024f, Ui3D.MutedText, 0.014f);
            Line("Space pictures: NASA, ESA, CSA, STScI, and ESA/Hubble & NASA, CC BY 4.0", 0.02f, Ui3D.MutedText, 0.014f);
            Line("Voices and orchestra: MuseScore_General and Fluid R3 GM soundfonts, MIT license", 0.02f, Ui3D.MutedText, 0.012f);
        }
    }
}
