import { BrowserRouter, Routes, Route } from "react-router-dom";

import {Home} from "./pages/Home/Home";
import {Flights} from "./pages/Flights/Flights";
import { Ticket } from "./pages/Ticket/Ticket";
import {Assistant} from "./pages/Assistant/Assistant";

import { NotFoundAny } from "./pages/NotFountAny/NotFoundAny";
import Layout from "./components/Layout/Layout";
import { Auth } from "./pages/Auth/Auth";
import { AirportProvider } from "./context/AirportContext";

export function App() {
  return (
    <AirportProvider>
    <BrowserRouter>
      <Routes>

        <Route element={<Layout />}>
          <Route path="/" element={<Home />} />
          <Route path="/flights" element={<Flights />} />
          <Route path="/ticket" element={<Ticket />} />
          <Route path="/assistant" element={<Assistant />} />
          <Route path="/auth" element={<Auth />} />
        </Route>

        <Route path="*" element={<NotFoundAny />} />

      </Routes>
    </BrowserRouter>
    </AirportProvider>
  );
}