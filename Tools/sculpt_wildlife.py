"""生成扩展动物的连续体表，运行 python Tools/sculpt_wildlife.py。"""
from pathlib import Path
import struct

from sculpt_animals import Volume, sculpt


# 与 FaunaMesh.Skin 共用米制坐标。脚爪、耳朵、尾巴和面部细节在游戏内补全。
FORMS = {
    "sloth": (.34, .147, .22, .14, .273, .29, .112, .038, .84),
    "koala": (.32, .168, .33, .18, .135, .508, .146, .041, .85),
    "monkey": (.30, .117, .38, .135, .24, .56, .113, .026, .86),
    "panda": (.70, .36, .615, .345, .71, .814, .239, .093, .86),
    "red_panda": (.31, .13, .217, .135, .322, .32, .094, .036, .87),
    "elephant": (1.62, .79, 1.98, .91, 1.68, 2.39, .628, .208, 1.0),
    "crocodile": (.91, .248, .26, .191, .88, .299, .197, .063, 1.0),
    "mole": (.108, .049, .056, .05, .079, .069, .036, .009, 1.36),
    "dog": (.429, .139, .438, .16, .473, .657, .126, .036, 1.27),
    "cat": (.238, .074, .211, .083, .244, .301, .069, .018, .85),
}


def hanging(v):
    v.ellipsoid((-.04, .19, 0), (.308, .15, .147), .035, .08)
    v.ellipsoid((.273, .29, 0), (.106, .114, .11), .041)
    v.ellipsoid((.336, .28, 0), (.067, .08, .09), .026)
    for side in (-1, 1):
        for end in (-1, 1):
            elbow = (.21 * end, .335, .154 * side)
            wrist = (.23 * end, .528, .052 * side)
            v.segment((.16 * end, .2, .085 * side), elbow, .068, .047, .03)
            v.segment(elbow, wrist, .05, .032, .017)
            v.segment(wrist, (.23 * end, .538, .014 * side), .032, .024, .009)


def seated(v, koala):
    if koala:
        v.ellipsoid((-.03, .214, 0), (.184, .23, .168), .05, -.28)
        v.ellipsoid((.135, .508, 0), (.135, .139, .155), .046)
        v.ellipsoid((.206, .469, 0), (.081, .073, .106), .026)
    else:
        v.ellipsoid((-.033, .237, 0), (.122, .24, .117), .037, -.47)
        v.segment((.05, .363, 0), (.24, .56, 0), .108, .082, .036)
        v.ellipsoid((.24, .56, 0), (.105, .118, .103), .024)
        v.ellipsoid((.313, .526, 0), (.078, .067, .071), .017)
    for s in (-1, 1):
        z = (.116 if koala else .092) * s
        knee = (.08, .128, 1.22 * z)
        v.segment((-.113, .118, .68 * z), knee, abs(z), .66 * abs(z), .029)
        v.segment(knee, (.19, .037, .85 * z), .64 * abs(z), .036, .015)
        v.ellipsoid((.22, .033, .86 * z), (.072, .035, .044), .013)
        elbow = (.157, .233, z * 1.27)
        hand = (.28, .143, z * .62)
        arm = .062 if koala else .04
        v.segment((.061, .348, z * .81), elbow, arm * 1.27, arm, .025)
        v.segment(elbow, hand, arm, arm * .65, .014)
        v.ellipsoid(hand, (.055, .034, .04), .015, -.53)


def elephant(v):
    v.ellipsoid((-.08, 1.95, 0), (1.57, .974, .808), .25)
    v.ellipsoid((-.92, 2.05, 0), (.77, .846, .723), .17)
    v.ellipsoid((1.68, 2.39, 0), (.676, .713, .611), .208, -.325)
    v.ellipsoid((1.94, 2.11, 0), (.403, .449, .465), .17)
    for s in (-1, 1):
        for end in (-1, 1):
            knee = (end * 1.063, .924, s * .484)
            foot = (end * 1.106, .207, s * .511)
            v.segment((end * .991, 1.97, s * .36), knee, .421, .215, .192)
            v.segment(knee, foot, .212, .19, .072)
            v.ellipsoid(foot, (.251, .24, .213), .055)


def crocodile(v):
    v.ellipsoid((0, .246, 0), (.866, .185, .26), .071)
    v.segment((.42, .26, 0), (.915, .297, 0), .19, .146, .055)
    v.ellipsoid((.9, .297, 0), (.247, .147, .206), .04)
    v.segment((.97, .254, 0), (1.47, .25, 0), (.15, .118, .191), (.1, .066, .111), .04)
    v.segment((-.443, .25, 0), (-1.36, .141, 0), .212, .121, .07)
    v.segment((-1.36, .141, 0), (-2.29, .032, 0), .12, .019, .018)
    for s in (-1, 1):
        for end in (-1, 1):
            knee = (.467 * end, .189, s * .348)
            foot = (.6 * end, .035, s * .387)
            v.segment((.52 * end, .253, s * .124), knee, .12, .079, .056)
            v.segment(knee, foot, .078, .038, .025)
            v.ellipsoid(foot, (.115, .039, .074), .018)


def mole(v):
    v.ellipsoid((-.016, .054, 0), (.105, .051, .049), .011)
    v.segment((.062, .066, 0), (.13, .06, 0), .041, .011, .012)
    for s in (-1, 1):
        v.segment((.036, .05, s * .025), (.055, .023, s * .067), .024, .017, .01)
        v.ellipsoid((.07, .023, .07 * s), (.026, .015, .017), .005)
        v.ellipsoid((-.073, .015, .036 * s), (.026, .015, .018), .006)


if __name__ == "__main__":
    target = Path(__file__).resolve().parents[1] / "Assets" / "Wildlife.bin"
    with target.open("wb") as output:
        for name, spec in FORMS.items():
            if name in ("panda", "red_panda", "dog", "cat"):
                sculpt(name, spec, output)
                continue
            bounds = None
            if name == "crocodile":
                bounds = ((-2.35, -.06, -.53), (1.64, .58, .53))
            if name == "mole":
                bounds = ((-.14, -.01, -.1), (.16, .13, .1))
            volume = Volume(spec[0], spec[5], bounds)
            if name in ("koala", "monkey"):
                seated(volume, name == "koala")
            else:
                builders = {"sloth": hanging, "elephant": elephant, "crocodile": crocodile, "mole": mole}
                builders[name](volume)
            output.write(struct.pack("<9f", *spec))
            volume.write(output)
