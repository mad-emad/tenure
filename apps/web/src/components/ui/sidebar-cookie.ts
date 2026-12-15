// The cookie that remembers a collapsed sidebar (10-interface.md UI-51). A plain module, because
// the signed-in layout reads it on the server, and a value exported from a client module is
// only a reference there.
export const sidebarCookie = "sidebar";
