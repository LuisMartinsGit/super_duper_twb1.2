"""The list of buildings: name -> builder, plot, depth of the base, what the sheet calls it."""
SET, INFO = {}, {}
def building(key, title, hx, hy, deep, size):
    def w(f): SET[key] = f; INFO[key] = dict(title=title, hx=hx, hy=hy, deep=deep, size=size); return f
    return w
