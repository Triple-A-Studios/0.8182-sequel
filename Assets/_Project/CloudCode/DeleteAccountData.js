// Cloud save and optional sign-in, Pass 5. Cloud Code script "DeleteAccountData". No parameters.
// Part of deleting an account: removes what only the server can remove, the caller's PRIVATE custom Cloud Save item "daily" (the attempt
// counter and run ticket, see GetDailyState). The client deletes the player's Default cloud data (the save) and the sign-in itself.
// It only ever touches the authenticated caller (context.playerId); a player cannot delete anybody else.
//
// Leaderboard entries are NOT deleted here: the Cloud Code Leaderboards SDK (1.1 and 2.0) has no delete method (only Unity's Admin API
// can remove an entry, and that needs a service-account key). The client renames the player before deleting, so the rows turn nameless.
//
// Result: { ok: true } or { ok: false, code: "NO_DELETE_METHOD" | "ERROR", message?, methods? }. A missing item is not an error.
// The method name below follows the SDK's naming (setPrivateCustomItem / getPrivateCustomItems); if the deployed SDK names it differently the
// script says so with the method list in "methods" (and logs it), instead of failing silently.
const { DataApi } = require("@unity-services/cloud-save-1.4");

const KEY = "daily";

module.exports = async ({ params, context, logger }) => {
  try {
    const api = new DataApi(context);
    if (typeof api.deletePrivateCustomItem !== "function") {
      const methods = Object.getOwnPropertyNames(Object.getPrototypeOf(api)).filter((name) => name !== "constructor");
      logger.error("DeleteAccountData: DataApi has no deletePrivateCustomItem. Methods: " + methods.join(", "));
      return { ok: false, code: "NO_DELETE_METHOD", methods };
    }

    try {
      await api.deletePrivateCustomItem(context.projectId, context.playerId, KEY);
    } catch (e) {
      if (!(e && e.response && e.response.status === 404)) throw e;
    }

    logger.info("DeleteAccountData ok");
    return { ok: true };
  } catch (e) {
    logger.error("DeleteAccountData failed: " + (e && e.message));
    return { ok: false, code: "ERROR", message: e && e.message };
  }
};
