#!/usr/bin/env python3
"""Update an MSI summary comment through libmsi, without changing other properties."""
import ctypes as c
import sys

library = c.CDLL("libmsi-1.0.so.0")
gobject = c.CDLL("libgobject-2.0.so.0")


def api(name, result, *parameters):
    function = getattr(library, name)
    function.restype, function.argtypes = result, parameters
    return function


database_new = api("libmsi_database_new", c.c_void_p, c.c_char_p, c.c_uint, c.c_char_p, c.c_void_p)
summary_new = api("libmsi_summary_info_new", c.c_void_p, c.c_void_p, c.c_uint, c.c_void_p)
set_string = api("libmsi_summary_info_set_string", c.c_int, c.c_void_p, c.c_int, c.c_char_p, c.c_void_p)
persist = api("libmsi_summary_info_persist", c.c_int, c.c_void_p, c.c_void_p)
commit = api("libmsi_database_commit", c.c_int, c.c_void_p, c.c_void_p)
gobject.g_object_unref.argtypes = [c.c_void_p]
database = database_new(sys.argv[1].encode(), 4, None, None)  # LIBMSI_DB_FLAGS_TRANSACT
if not database:
    raise RuntimeError("Could not open MSI summary for update.")
summary = None
try:
    summary = summary_new(database, 1, None)
    if not summary or not set_string(summary, 6, sys.argv[2].encode(), None):
        raise RuntimeError("Could not set MSI summary comment.")
    if not persist(summary, None) or not commit(database, None):
        raise RuntimeError("Could not persist MSI summary comment.")
finally:
    if summary:
        gobject.g_object_unref(summary)
    gobject.g_object_unref(database)
