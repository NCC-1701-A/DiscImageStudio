#!/usr/bin/env python3
"""Read the delivered Setup's native PE resources; never execute the installer."""
import json
from pathlib import Path
import struct
import sys
import xml.etree.ElementTree as ET

data = Path(sys.argv[1]).read_bytes()


def u16(offset):
    return struct.unpack_from("<H", data, offset)[0]


def u32(offset):
    return struct.unpack_from("<I", data, offset)[0]


pe = u32(0x3c)
assert data[pe:pe + 4] == b"PE\0\0"
assert u16(pe + 4) == 0x8664
optional = pe + 24
assert u16(optional) == 0x20b
assert u16(optional + 68) == 2
is_apphost = "--app" in sys.argv
if not is_apphost:
    assert u32(optional + 112 + 14 * 8 + 4) > 0  # CLR header for the Framework launchers
sections = pe + 24 + u16(pe + 20)


def raw(rva):
    for index in range(u16(pe + 6)):
        section = sections + index * 40
        virtual_size, address, size, pointer = struct.unpack_from("<4I", data, section + 8)
        if address <= rva < address + max(size, virtual_size):
            return pointer + rva - address
    raise ValueError("Resource RVA outside PE sections")


root = raw(u32(optional + 112 + 2 * 8))


def entries(offset):
    count = u16(offset + 12) + u16(offset + 14)
    return [struct.unpack_from("<2I", data, offset + 16 + 8 * index) for index in range(count)]


types = dict(entries(root))
assert 3 in types and 14 in types  # Native icon and icon group


def resource(kind):
    child = types[kind]
    while child & 0x80000000:
        child = entries(root + (child & 0x7fffffff))[0][1]
    rva, size = struct.unpack_from("<2I", data, root + child)
    return data[raw(rva):raw(rva) + size]


version = resource(16)
signature = version.index(struct.pack("<I", 0xfeef04bd))
fixed = struct.unpack_from("<13I", version, signature)


def version_string(ms, ls):
    return ".".join(map(str, [ms >> 16, ms & 0xffff, ls >> 16, ls & 0xffff]))


file_version = version_string(fixed[2], fixed[3])
product_version = version_string(fixed[4], fixed[5])
expected_version = sys.argv[2] if len(sys.argv) > 2 else "10.0.3.0"
if expected_version == "--read-version":
    expected_version = file_version
assert file_version == expected_version
expected_product = expected_version.rsplit(".", 1)[0] + ".0" if is_apphost else expected_version
assert product_version == expected_product
manifest = ET.fromstring(resource(24))
level = manifest.find(".//{urn:schemas-microsoft-com:asm.v3}requestedExecutionLevel")
assert level is not None and level.attrib["level"] == "asInvoker"
result = dict(machine="AMD64", format="PE32+", subsystem="Windows GUI",
              nativeIconPresent=True, executableKind="apphost" if is_apphost else "Framework launcher",
              fileVersion=file_version, productVersion=product_version,
              launcherExecutionLevel=level.attrib["level"],
              signed=u32(optional + 112 + 4 * 8 + 4) != 0)
if "--winui" in sys.argv:
    classes = {node.get("name") for node in manifest.iter("{urn:schemas-microsoft-com:winrt.v1}activatableClass")}
    assert {"Microsoft.UI.Xaml.Application", "Microsoft.UI.Dispatching.DispatcherQueue"} <= classes
    result["winrtActivationClasses"] = len(classes)
print(json.dumps(result, indent=2))
