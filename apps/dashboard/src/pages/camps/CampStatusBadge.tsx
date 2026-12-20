import { campStatusLabels, type CampDisplayStatus } from "../../utils/campFormat";
import "./CampStatusBadge.css";

type Props = {
    status: CampDisplayStatus;
};

/** Gekleurde badge met de (weergave)status van een kamp. */
const CampStatusBadge = ({ status }: Props) => (
    <span className={`camp-status camp-status-${status}`}>{campStatusLabels[status]}</span>
);

export default CampStatusBadge;
