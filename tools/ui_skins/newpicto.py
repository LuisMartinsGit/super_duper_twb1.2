"""Pictograms the old set lacks, or had in a shape that means something in a real faith: drawn flat and white like the rest."""
from look import *
from paths import NEW as D
def pic(name, fn, n=256, k=4):
    S = cairo.ImageSurface(cairo.FORMAT_ARGB32, n*k, n*k); c = cairo.Context(S); c.scale(n*k/24, n*k/24); c.set_source_rgba(1, 1, 1, 1); c.set_line_cap(cairo.LINE_CAP_ROUND); c.set_line_join(cairo.LINE_JOIN_ROUND); fn(c); S.flush(); a = np.frombuffer(S.get_data(), np.uint8).reshape(n*k, n*k, 4)[..., 3]; im = np.full((n, n, 4), 255, np.uint8); im[..., 3] = cv2.resize(a, (n, n), interpolation=cv2.INTER_AREA); os.makedirs(os.path.dirname(D+name), exist_ok=True); cv2.imwrite(D+name+".png", im)
def P(c, p, close=True): c.new_path(); c.move_to(*p[0]); [c.line_to(*q) for q in p[1:]]; close and c.close_path()
def cut(c, f): c.set_operator(cairo.OPERATOR_CLEAR); f(); c.set_operator(cairo.OPERATOR_OVER)
def candle(c):                                                      # a candle in its holder
    P(c, [(9, 11), (15, 11), (15, 18.5), (9, 18.5)]); c.fill(); c.new_path(); c.move_to(12, 1.8); c.curve_to(15.4, 5.2, 14.9, 9.0, 12, 9.4); c.curve_to(9.1, 9.0, 8.8, 5.6, 12, 1.8); c.fill(); P(c, [(4.4, 19.4), (19.6, 19.4), (17.4, 22.4), (6.6, 22.4)]); c.fill(); cut(c, lambda: (c.set_line_width(1.0), P(c, [(11.2, 11), (11.2, 14.2)], False), c.stroke()))
def smoke(c):                                                       # a veil of smoke
    for x, y, r in ((8, 14.4, 4.4), (13.4, 11.2, 5.4), (17.6, 15.0, 3.8), (12, 16, 3.6)): c.new_path(); c.arc(x, y, r, 0, 7); c.fill()
    P(c, [(7, 15), (18.4, 15), (18.4, 18.8), (7, 18.8)]); c.fill(); c.set_line_width(1.7); [(P(c, [(x, 21.4), (x+l, 21.4)], False), c.stroke()) for x, l in ((5.2, 5.0), (13.2, 6.0))]; c.new_path(); c.arc(7.2, 5.6, 1.7, 0, 7); c.fill(); c.new_path(); c.arc(18.8, 6.2, 1.2, 0, 7); c.fill()
def pavise(c):                                                      # the archer's great shield on its prop
    c.new_path(); c.move_to(6.4, 4.4); c.curve_to(9, 1.6, 15, 1.6, 17.6, 4.4); c.line_to(17.6, 19.6); c.curve_to(15, 22.2, 9, 22.2, 6.4, 19.6); c.close_path(); c.fill()
    cut(c, lambda: (c.set_line_width(1.0), c.new_path(), c.move_to(8.6, 5.6), c.curve_to(10.4, 4.0, 13.6, 4.0, 15.4, 5.6), c.line_to(15.4, 18.4), c.curve_to(13.6, 20.0, 10.4, 20.0, 8.6, 18.4), c.close_path(), c.stroke())); cut(c, lambda: (P(c, [(11.1, 6.4), (12.9, 6.4), (13.4, 17.6), (10.6, 17.6)]), c.fill()))
def reckless(c):                                                    # an axe swung through, and what flies from it
    c.save(); c.translate(13.6, 11.2); c.rotate(-.72); P(c, [(-.9, -8.2), (.9, -8.2), (.9, 10.6), (-.9, 10.6)]); c.fill(); c.new_path(); c.move_to(.6, -7.4); c.curve_to(3.4, -8.4, 5.8, -9.0, 7.4, -9.0); c.curve_to(9.0, -5.8, 8.6, -1.6, 6.4, 1.6); c.curve_to(4.8, -.2, 2.8, -1.6, .6, -2.2); c.close_path(); c.fill(); c.restore()
    c.set_line_width(1.35); [(P(c, q, False), c.stroke()) for q in ([(2.2, 9.6), (6.6, 8.4)], [(2.6, 14.0), (6.2, 12.0)], [(5.0, 4.4), (8.6, 5.4)], [(4.6, 18.2), (7.6, 15.6)])]
def blind(c):                                                       # an eye that cannot look
    c.new_path(); c.move_to(1.8, 12); c.curve_to(6.4, 5.2, 17.6, 5.2, 22.2, 12); c.curve_to(17.6, 18.8, 6.4, 18.8, 1.8, 12); c.close_path(); c.fill(); cut(c, lambda: (c.new_path(), c.arc(12, 12, 4.6, 0, 7), c.fill())); c.new_path(); c.arc(12, 12, 2.4, 0, 7); c.fill(); cut(c, lambda: (c.set_line_width(4.2), P(c, [(4.4, 20.4), (19.6, 3.6)], False), c.stroke())); c.set_line_width(1.9); P(c, [(4.4, 20.4), (19.6, 3.6)], False); c.stroke()
for n, f in (("Picto/blind", blind), ("Picto/candle", candle), ("Picto/smoke", smoke), ("Tech/Pavise", pavise), ("Tech/RecklessAttack", reckless)): pic(n, f)
