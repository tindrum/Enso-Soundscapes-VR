// Enso Soundscapes (Unity port) — where rides into the Mandelbrot set on the monolith end (MandelbrotRide.cs): 36 tiny copies of the whole set, each in the
// middle of a lot of color. There are six in each of six areas, from shallow (a shorter ride) to deep, and none is the mirror image of another, so what you
// find on the left is not what you find on the right. Where you steer decides which.
// Tools/mandelbrot_ends found them, picked the most colorful ones and wrote this list.
namespace Enso
{
    /// <summary>A copy: a point w of the whole set is at X + iY + (SizeX + i SizeY) * w.</summary>
    public readonly struct MandelbrotEnd
    {
        public readonly double X, Y, SizeX, SizeY;
        public MandelbrotEnd(double x, double y, double sizeX, double sizeY) { X = x; Y = y; SizeX = sizeX; SizeY = sizeY; }
        public double Size => System.Math.Sqrt(SizeX * SizeX + SizeY * SizeY);
        public double Slant => System.Math.Atan2(SizeY, SizeX);
    }

    public static class MandelbrotEnds
    {
        // The areas are named for the set as it stands on the monolith, with its spike up.
        public static readonly MandelbrotEnd[] All =
        {
            // The spike at the top
            new MandelbrotEnd(-1.7588096083147582, 0.01899502227352343, 0.0001334558536057819, -8.680116208515581E-05),
            new MandelbrotEnd(-1.7836177616336404, 0, 7.073628691263492E-05, 0),
            new MandelbrotEnd(-1.7479856411181582, 0.011308575255223845, 6.542783309018284E-06, 2.195909927133265E-05),
            new MandelbrotEnd(-1.6412785021454204, 0, 8.185471587972995E-06, 0),
            new MandelbrotEnd(-1.721923076425167, 0.0008442781263047702, -4.290252511197567E-06, 1.4779213277321374E-07),
            new MandelbrotEnd(-1.69884570078258, 0, 1.4296826332569261E-06, 0),
            // The right side branch
            new MandelbrotEnd(-0.14332271645442476, 1.018962627654395, 9.015345572081344E-05, 1.4938080546079826E-05),
            new MandelbrotEnd(-0.17071708676761232, 1.0897150236274105, -3.666021319694293E-05, 1.546386299476256E-05),
            new MandelbrotEnd(-0.11744392140011092, 0.9642712057428325, -1.4954058517998083E-05, -3.935099502758153E-06),
            new MandelbrotEnd(-0.1544546176436161, 1.104395461077708, 1.1336970540982399E-06, 6.7712624517577355E-06),
            new MandelbrotEnd(-0.14057177285713068, 0.9757352971001043, -3.446850256734449E-06, -2.7290374921775124E-06),
            new MandelbrotEnd(-0.14314266060396466, 0.9910978114622621, -1.0906649696654436E-06, 2.183811352155362E-08),
            // The left side branch
            new MandelbrotEnd(-0.18317344998232038, -1.0915604291868615, 8.412392665511722E-05, -1.978045517982153E-05),
            new MandelbrotEnd(-0.09567789361529967, -0.9589602979879287, -4.403454429062131E-05, -2.3938807678111248E-05),
            new MandelbrotEnd(-0.20728383545566642, -1.117480772494963, -1.5957356881457905E-05, 1.495427333419144E-05),
            new MandelbrotEnd(-0.22491595128674005, -1.1162601574549917, -9.190698296266142E-07, -6.684551220793072E-06),
            new MandelbrotEnd(-0.18027971196441403, -1.0219373648812808, -4.560322699177699E-06, 2.5805459235123795E-06),
            new MandelbrotEnd(-0.16049679000793807, -1.047894809482678, 3.952898827238538E-07, 1.6185002677319689E-06),
            // The right cleft between the head and the body
            new MandelbrotEnd(-0.8001365403521774, 0.1738174339835074, 7.781613029235294E-05, -3.7194530581482514E-05),
            new MandelbrotEnd(-0.7903384288197917, 0.15714575907888917, 6.178110568404234E-05, -3.260929234102825E-05),
            new MandelbrotEnd(-0.8211536160234394, 0.19933703321630558, 1.8094893621739872E-05, -5.221806379420768E-06),
            new MandelbrotEnd(-0.7495318698966421, 0.06091160177782936, 4.591384355716265E-06, 3.313874940088053E-06),
            new MandelbrotEnd(-0.7816734643369931, 0.1370180048129506, 1.8694926800572442E-06, 3.5056387864121733E-06),
            new MandelbrotEnd(-0.7439301767801557, 0.12109897491370655, -1.075645380072629E-06, 1.168195871775703E-06),
            // The left cleft
            new MandelbrotEnd(-0.7402502474274333, -0.17258882546625953, -7.672434589825885E-05, -1.0260851640871302E-05),
            new MandelbrotEnd(-0.7830961466913268, -0.14922930645921892, -1.4954541725572737E-05, -3.359040278963128E-05),
            new MandelbrotEnd(-0.7967427304798389, -0.1663061320107717, -9.428295474073452E-06, -9.968597705193989E-06),
            new MandelbrotEnd(-0.7440769033446603, -0.20620911029516126, 2.595886716631997E-06, 1.1803324740543616E-05),
            new MandelbrotEnd(-0.8325095831712388, -0.21653490651283797, 1.81791151249453E-06, 2.2378685079397233E-06),
            new MandelbrotEnd(-0.7618514391039681, -0.08446127632568771, 1.5151479973495676E-06, -1.6077914233573378E-06),
            // The dimple at the bottom
            new MandelbrotEnd(0.3131084592660636, 0.02871416801636328, 2.684534691788316E-06, -9.510884197163359E-05),
            new MandelbrotEnd(0.31689117102306297, -0.02972050256505615, 2.3745696180016586E-05, 6.749917715607927E-05),
            new MandelbrotEnd(0.2725992508157994, 0.005344559240618455, -4.10870140989937E-07, -1.4600049035238796E-05),
            new MandelbrotEnd(0.2763999230815136, -0.006603842403709454, -1.9927942653888606E-06, -6.814211404391825E-06),
            new MandelbrotEnd(0.310419590763973, 0.026841447669827795, 1.880033486723612E-06, -4.994208803616245E-06),
            new MandelbrotEnd(0.30122071462816147, -0.019794307404852513, 1.2214553027502977E-06, -1.5555490819948032E-06),
        };
    }
}
