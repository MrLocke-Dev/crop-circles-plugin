import numpy as np
def load(p):
    V=[];T=[];F=[];obj=[];cur=None
    for l in open(p):
        if l.startswith('v '): V.append([float(x) for x in l.split()[1:4]])
        elif l.startswith('vt '): T.append([float(x) for x in l.split()[1:3]])
        elif l.startswith('o '): cur=l.split()[1]
        elif l.startswith('f '):
            idx=[w.split('/') for w in l.split()[1:]]
            for i in range(1,len(idx)-1):
                tri=[idx[0],idx[i],idx[i+1]]
                F.append(([int(a[0])-1 for a in tri],[int(a[1])-1 for a in tri])); obj.append(cur)
    return np.array(V),np.array(T),F,obj
